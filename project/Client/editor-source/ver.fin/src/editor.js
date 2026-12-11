import { Editor } from '@tiptap/core'
import StarterKit from '@tiptap/starter-kit'
import Italic from '@tiptap/extension-italic'
import Underline from '@tiptap/extension-underline'
import { TextStyle } from '@tiptap/extension-text-style'
import { Color } from '@tiptap/extension-color'
import Placeholder from '@tiptap/extension-placeholder'
import Image from '@tiptap/extension-image'
import './style.css'

const toolbarShell = document.querySelector('.toolbar-shell')
const toolbar = document.querySelector('.toolbar')
const toggleButton = document.querySelector('.toolbar-toggle')
const colorPopover = document.querySelector('.color-popover')
const contextMenu = document.querySelector('.editor-context-menu')
const colorButton = toolbar.querySelector('[data-action="color"]')

function debugLog(event, details = {}) {
  console.info(`[NoteEditor] ${event}`, details)
}

function sendToHost(message) {
  const payload = JSON.stringify(message)
  debugLog('host message', message)
  if (typeof window.invokeCSharpAction === 'function') window.invokeCSharpAction(payload)
  else debugLog('host bridge unavailable', { type: message.type })
}

// Image node with a small resize handle. Only the width is persisted; the
// browser keeps the original aspect ratio, so images are never stretched.
const ResizableImage = Image.extend({
  addAttributes() {
    return {
      ...this.parent?.(),
      width: {
        default: null,
        parseHTML: element => {
          const attributeWidth = element.getAttribute('width')
          const styleWidth = element.style?.width
          const value = Number.parseFloat(attributeWidth || styleWidth || '')
          return Number.isFinite(value) && value > 0 ? Math.round(value) : null
        },
        renderHTML: attributes => attributes.width
          ? { width: String(Math.round(attributes.width)) }
          : {},
      },
    }
  },
  addNodeView() {
    return ({ node, getPos, editor }) => {
      const wrapper = document.createElement('span')
      wrapper.className = 'image-node-view'
      wrapper.contentEditable = 'false'

      const image = document.createElement('img')
      image.draggable = false
      const resizeHandle = document.createElement('span')
      resizeHandle.className = 'image-resize-handle'
      resizeHandle.setAttribute('role', 'button')
      resizeHandle.setAttribute('aria-label', 'Изменить размер изображения')
      resizeHandle.title = 'Перетащите, чтобы изменить размер'
      wrapper.append(image, resizeHandle)

      let currentNode = node
      let resizing = false
      let startPointerX = 0
      let startWidth = 0
      let nextWidth = 0

      const renderNode = current => {
        image.src = current.attrs.src || ''
        image.alt = current.attrs.alt || ''
        image.title = current.attrs.title || ''
        image.style.width = current.attrs.width ? `${current.attrs.width}px` : ''
      }
      renderNode(node)

      const onPointerMove = event => {
        if (!resizing) return
        const maxWidth = Math.max(64, editor.view.dom.clientWidth)
        nextWidth = Math.round(clamp(startWidth + event.clientX - startPointerX, 64, maxWidth))
        image.style.width = `${nextWidth}px`
      }
      const finishResize = event => {
        if (!resizing) return
        resizing = false
        try { resizeHandle.releasePointerCapture(event.pointerId) } catch { /* capture may already be released */ }
        resizeHandle.removeEventListener('pointermove', onPointerMove)
        resizeHandle.removeEventListener('pointerup', finishResize)
        resizeHandle.removeEventListener('pointercancel', cancelResize)

        if (nextWidth > 0 && Math.round(nextWidth) !== Math.round(startWidth)) {
          try {
            // Commit the width directly to the ProseMirror document. A DOM-only
            // width would disappear on reload; this transaction is what makes
            // editor.getJSON() and the host's file save contain attrs.width.
            const position = getPos()
            if (typeof position !== 'number') throw new Error('Позиция изображения больше недоступна.')
            const nodeAtPosition = editor.state.doc.nodeAt(position)
            if (!nodeAtPosition || nodeAtPosition.type.name !== currentNode.type.name) {
              throw new Error('Не удалось найти изображение для сохранения размера.')
            }

            const transaction = editor.state.tr.setNodeMarkup(position, undefined, {
              ...nodeAtPosition.attrs,
              width: Math.round(nextWidth),
            })
            editor.view.dispatch(transaction)

            const savedNode = editor.state.doc.nodeAt(position)
            const savedWidth = savedNode?.attrs?.width
            if (savedWidth !== Math.round(nextWidth)) {
              throw new Error(`Размер не попал в документ: ожидалось ${Math.round(nextWidth)}, получено ${savedWidth}.`)
            }

            debugLog('image resized and committed to document', {
              width: savedWidth,
              src: savedNode.attrs.src,
              position,
            })
          } catch (error) {
            image.style.width = currentNode.attrs.width ? `${currentNode.attrs.width}px` : ''
            console.error('[NoteEditor] failed to persist image width', error)
          }
        }
      }
      const cancelResize = event => {
        if (!resizing) return
        resizing = false
        image.style.width = currentNode.attrs.width ? `${currentNode.attrs.width}px` : ''
        try { resizeHandle.releasePointerCapture(event.pointerId) } catch { /* no active capture */ }
        resizeHandle.removeEventListener('pointermove', onPointerMove)
        resizeHandle.removeEventListener('pointerup', finishResize)
        resizeHandle.removeEventListener('pointercancel', cancelResize)
        debugLog('image resize cancelled')
      }
      resizeHandle.addEventListener('pointerdown', event => {
        if (event.button !== 0) return
        event.preventDefault()
        event.stopPropagation()
        const position = getPos()
        if (typeof position === 'number') editor.commands.setNodeSelection(position)
        const rect = image.getBoundingClientRect()
        startPointerX = event.clientX
        startWidth = rect.width
        nextWidth = startWidth
        resizing = true
        resizeHandle.setPointerCapture(event.pointerId)
        resizeHandle.addEventListener('pointermove', onPointerMove)
        resizeHandle.addEventListener('pointerup', finishResize)
        resizeHandle.addEventListener('pointercancel', cancelResize)
        debugLog('image resize started', { width: Math.round(startWidth), src: currentNode.attrs.src })
      })

      return {
        dom: wrapper,
        update(updatedNode) {
          if (updatedNode.type !== currentNode.type) return false
          currentNode = updatedNode
          renderNode(updatedNode)
          return true
        },
        selectNode() { wrapper.classList.add('is-selected') },
        deselectNode() { wrapper.classList.remove('is-selected') },
        stopEvent(event) { return event.target === resizeHandle || resizeHandle.contains(event.target) },
        ignoreMutation() { return true },
      }
    }
  },
})

const editor = new Editor({
  element: document.querySelector('#editor'),
  extensions: [
    StarterKit.configure({
      blockquote: false,
      codeBlock: false,
      italic: false,
      underline: false, // Underline is registered explicitly below; avoid duplicate extension name.
      heading: { levels: [1, 2, 3] },
    }),
    Italic,
    Underline,
    TextStyle,
    Color.configure({ types: ['textStyle'] }),
    ResizableImage.configure({ inline: false, allowBase64: false }),
    Placeholder.configure({ placeholder: 'Начните писать заметку...' }),
  ],
  content: { type: 'doc', content: [{ type: 'paragraph' }] },
  onUpdate: ({ editor }) => {
    updateToolbar()
    sendToHost({ type: 'documentChanged', document: editor.getJSON() })
  },
  onSelectionUpdate: updateToolbar,
  onTransaction: updateToolbar,
})

const actions = {
  bold: () => editor.chain().focus().toggleBold().run(),
  italic: () => editor.chain().focus().toggleItalic().run(),
  underline: () => editor.chain().focus().toggleUnderline().run(),
  strike: () => editor.chain().focus().toggleStrike().run(),
  paragraph: () => editor.chain().focus().setParagraph().run(),
  h1: () => editor.chain().focus().toggleHeading({ level: 1 }).run(),
  h2: () => editor.chain().focus().toggleHeading({ level: 2 }).run(),
  h3: () => editor.chain().focus().toggleHeading({ level: 3 }).run(),
  bulletList: () => editor.chain().focus().toggleBulletList().run(),
  orderedList: () => editor.chain().focus().toggleOrderedList().run(),
  undo: () => editor.chain().focus().undo().run(),
  redo: () => editor.chain().focus().redo().run(),
  image: () => sendToHost({ type: 'requestImage' }),
}

function runAction(name, source = 'toolbar') {
  const action = actions[name]
  if (!action) { debugLog('unknown action', { name, source }); return false }
  try {
    const result = action()
    debugLog('action executed', { name, source, result })
    return result
  } catch (error) {
    console.error(`[NoteEditor] action failed: ${name}`, error)
    return false
  }
}

function updateToolbar() {
  if (!editor || !toolbar) return
  const undoButton = toolbar.querySelector('[data-action="undo"]')
  const redoButton = toolbar.querySelector('[data-action="redo"]')
  if (undoButton) undoButton.disabled = !editor.can().undo()
  if (redoButton) redoButton.disabled = !editor.can().redo()

  const activeActions = {
    bold: editor.isActive('bold'), italic: editor.isActive('italic'),
    underline: editor.isActive('underline'), strike: editor.isActive('strike'),
    paragraph: editor.isActive('paragraph'),
    h1: editor.isActive('heading', { level: 1 }),
    h2: editor.isActive('heading', { level: 2 }),
    h3: editor.isActive('heading', { level: 3 }),
    bulletList: editor.isActive('bulletList'), orderedList: editor.isActive('orderedList'),
  }
  for (const [action, active] of Object.entries(activeActions)) {
    const button = toolbar.querySelector(`[data-action="${action}"]`)
    if (!button) continue
    button.classList.toggle('is-active', active)
    button.setAttribute('aria-pressed', String(active))
  }
  const currentColor = editor.getAttributes('textStyle').color
  const colorIcon = colorButton.querySelector('.color-icon')
  colorIcon.style.color = currentColor || 'var(--page-fg)'
  colorButton.classList.toggle('is-active', Boolean(currentColor))
}

function applyColor(color) {
  const chain = editor.chain().focus()
  const result = color === 'default' ? chain.unsetColor().run() : chain.setColor(color).run()
  debugLog('text color changed', { color, result })
  closeColorPopover()
  closeContextMenu()
}

function openColorPopover(anchor) {
  const rect = anchor.getBoundingClientRect()
  colorPopover.hidden = false
  const popRect = colorPopover.getBoundingClientRect()
  colorPopover.style.left = `${clamp(rect.left, 8, window.innerWidth - popRect.width - 8)}px`
  colorPopover.style.top = `${clamp(rect.bottom + 7, 8, window.innerHeight - popRect.height - 8)}px`
  colorButton.setAttribute('aria-expanded', 'true')
}
function closeColorPopover() {
  colorPopover.hidden = true
  colorButton.setAttribute('aria-expanded', 'false')
}
function closeContextMenu() { contextMenu.hidden = true }

function collectImageWidths(node, widths = []) {
  if (!node || typeof node !== 'object') return widths
  if (node.type === 'image') widths.push(node.attrs?.width ?? null)
  for (const child of node.content || []) collectImageWidths(child, widths)
  return widths
}

function toggleToolbar() {
  const previousToggleRect = toggleButton.getBoundingClientRect()
  const willCollapse = !toolbarShell.classList.contains('is-collapsed')

  toolbarShell.classList.toggle('is-collapsed', willCollapse)
  const nextToggleRect = toggleButton.getBoundingClientRect()
  const shellRect = toolbarShell.getBoundingClientRect()

  // Keep the toggle button at the same screen position. This is especially
  // important when it moves from the far right of the expanded toolbar to
  // the first and only visible control in the collapsed toolbar.
  setToolbarPosition(
    shellRect.left + previousToggleRect.left - nextToggleRect.left,
    shellRect.top + previousToggleRect.top - nextToggleRect.top,
  )

  toggleButton.setAttribute('aria-expanded', String(!willCollapse))
  toggleButton.setAttribute('aria-label', willCollapse ? 'Развернуть панель' : 'Свернуть панель')
  toggleButton.title = willCollapse ? 'Развернуть панель' : 'Свернуть панель'
  toggleButton.textContent = willCollapse ? '‹' : '›'
  toolbarShell.dataset.dock = 'free'
  debugLog(willCollapse ? 'toolbar collapsed' : 'toolbar expanded')
}

// Keep editor selection when toolbar, color palette, or context-menu controls are clicked.
for (const element of [toolbar, colorPopover, contextMenu]) {
  element.addEventListener('mousedown', (event) => {
    if (event.target.closest('button')) event.preventDefault()
  })
}

toolbar.addEventListener('click', (event) => {
  const toggle = event.target.closest('.toolbar-toggle')
  if (toggle) {
    toggleToolbar()
    return
  }

  const button = event.target.closest('button[data-action]')
  if (!button || button.disabled) return
  if (button.dataset.action === 'color') {
    if (colorPopover.hidden) openColorPopover(button)
    else closeColorPopover()
    return
  }
  runAction(button.dataset.action, 'toolbar')
  updateToolbar()
})

colorPopover.addEventListener('click', (event) => {
  const button = event.target.closest('button[data-color]')
  if (button) applyColor(button.dataset.color)
})

contextMenu.addEventListener('click', (event) => {
  const color = event.target.closest('button[data-color]')
  if (color) { applyColor(color.dataset.color); return }
  const button = event.target.closest('button[data-context-action]')
  if (!button) return
  runAction(button.dataset.contextAction, 'context-menu')
  closeContextMenu()
  updateToolbar()
})

// A custom context menu is shown only over the editor.
document.querySelector('#editor').addEventListener('contextmenu', (event) => {
  event.preventDefault()
  debugLog('context menu opened', { x: event.clientX, y: event.clientY })
  closeColorPopover()
  contextMenu.hidden = false
  const width = contextMenu.offsetWidth
  const height = contextMenu.offsetHeight
  contextMenu.style.left = `${clamp(event.clientX, 8, window.innerWidth - width - 8)}px`
  contextMenu.style.top = `${clamp(event.clientY, 8, window.innerHeight - height - 8)}px`
})

document.addEventListener('pointerdown', (event) => {
  if (!event.target.closest('.color-popover, [data-action="color"]')) closeColorPopover()
  // Clicking back into the document dismisses the menu; a right click opens
  // it again in the subsequent contextmenu event.
  if (!event.target.closest('.editor-context-menu')) closeContextMenu()
})
document.addEventListener('keydown', (event) => {
  if (event.key === 'Escape') {
    closeColorPopover()
    closeContextMenu()
  }
})

const editorElement = document.querySelector('#editor')
// Any keyboard interaction in the editor dismisses the menu before editing.
editorElement.addEventListener('keydown', () => closeContextMenu(), true)
// beforeinput covers IME, paste, and input methods which do not always emit
// a conventional keydown event (e.g. on-screen keyboards).
editorElement.addEventListener('beforeinput', () => {
  closeContextMenu()
  closeColorPopover()
}, true)
editorElement.addEventListener('input', () => closeContextMenu(), true)
window.addEventListener('resize', () => { closeColorPopover(); closeContextMenu() })

// Floating toolbar: every part of the panel can be used as a drag surface.
// A click remains a click; dragging starts only after the pointer crosses a small threshold.
let dragCandidate = false
let dragging = false
let dragPointerId = null
let dragOffsetX = 0
let dragOffsetY = 0
let startX = 0
let startY = 0
let lastX = 0
let lastY = 0
let lastTime = 0
let velocity = 0
let velocityX = 0
let velocityY = 0
let suppressNextToolbarClick = false

function clamp(value, min, max) { return Math.min(Math.max(value, min), max) }
function setToolbarPosition(left, top) {
  const rect = toolbarShell.getBoundingClientRect()
  toolbarShell.style.left = `${clamp(left, 0, Math.max(0, window.innerWidth - rect.width))}px`
  toolbarShell.style.top = `${clamp(top, 0, Math.max(0, window.innerHeight - rect.height))}px`
  toolbarShell.style.right = 'auto'
  toolbarShell.style.bottom = 'auto'
}
function dockToolbar(corner = 'bottom-right') {
  const rect = toolbarShell.getBoundingClientRect()
  const margin = 14
  const left = corner.endsWith('right') ? window.innerWidth - rect.width - margin : margin
  const top = corner.startsWith('bottom') ? window.innerHeight - rect.height - margin : margin
  toolbarShell.dataset.dock = corner
  setToolbarPosition(left, top)
}
function snapOrKeepPosition() {
  const rect = toolbarShell.getBoundingClientRect()
  const margin = 14
  const corners = [
    { name: 'top-left', x: margin, y: margin },
    { name: 'top-right', x: window.innerWidth - rect.width - margin, y: margin },
    { name: 'bottom-left', x: margin, y: window.innerHeight - rect.height - margin },
    { name: 'bottom-right', x: window.innerWidth - rect.width - margin, y: window.innerHeight - rect.height - margin },
  ]
  const nearest = corners.reduce((best, corner) => {
    const distance = Math.hypot(rect.left - corner.x, rect.top - corner.y)
    return !best || distance < best.distance ? { ...corner, distance } : best
  }, null)
  const nearCorner = nearest.distance <= 72
  const towardX = nearest.x - rect.left
  const towardY = nearest.y - rect.top
  const movingTowardCorner = velocityX * towardX + velocityY * towardY > 0
  const fastTowardCorner = velocity >= 0.85 && movingTowardCorner && nearest.distance <= 230
  if (nearCorner || fastTowardCorner) {
    dockToolbar(nearest.name)
    debugLog('toolbar snapped to corner', { corner: nearest.name, distance: Math.round(nearest.distance), velocity: Number(velocity.toFixed(2)) })
  } else {
    toolbarShell.dataset.dock = 'free'
    setToolbarPosition(rect.left, rect.top)
    debugLog('toolbar kept free position', { left: Math.round(rect.left), top: Math.round(rect.top), velocity: Number(velocity.toFixed(2)) })
  }
}

function beginToolbarDrag(event) {
  if (event.button !== 0 || dragCandidate || dragging) return
  dragCandidate = true
  dragPointerId = event.pointerId
  startX = lastX = event.clientX
  startY = lastY = event.clientY
  lastTime = performance.now()
  velocity = velocityX = velocityY = 0
  const rect = toolbarShell.getBoundingClientRect()
  dragOffsetX = event.clientX - rect.left
  dragOffsetY = event.clientY - rect.top
}

function moveToolbarDrag(event) {
  if (!dragCandidate || event.pointerId !== dragPointerId) return
  const dx = event.clientX - startX
  const dy = event.clientY - startY
  if (!dragging && Math.hypot(dx, dy) > 4) {
    dragging = true
    document.documentElement.classList.add('is-toolbar-dragging')
    toolbar.setPointerCapture(event.pointerId)
    debugLog('toolbar drag started', { x: startX, y: startY })
  }
  if (!dragging) return
  event.preventDefault()
  const now = performance.now()
  const elapsed = Math.max(1, now - lastTime)
  velocityX = (event.clientX - lastX) / elapsed
  velocityY = (event.clientY - lastY) / elapsed
  velocity = Math.hypot(velocityX, velocityY)
  lastX = event.clientX
  lastY = event.clientY
  lastTime = now
  setToolbarPosition(event.clientX - dragOffsetX, event.clientY - dragOffsetY)
}

function finishToolbarDrag(event) {
  if (!dragCandidate || (event && event.pointerId !== dragPointerId)) return
  const wasDragging = dragging
  dragCandidate = false
  dragging = false
  dragPointerId = null
  if (wasDragging) {
    document.documentElement.classList.remove('is-toolbar-dragging')
    suppressNextToolbarClick = true
    // A click generated by the same pointer sequence is dispatched before
    // the next animation frame. Clear the guard afterwards so that a WebView
    // which omits click after pointer capture cannot block the next real click.
    requestAnimationFrame(() => { suppressNextToolbarClick = false })
    snapOrKeepPosition()
    debugLog('toolbar drag finished')
  }
}

function cancelToolbarDrag() {
  if (!dragCandidate && !dragging) return
  dragCandidate = false
  dragging = false
  dragPointerId = null
  document.documentElement.classList.remove('is-toolbar-dragging')
  debugLog('toolbar drag cancelled')
}

toolbar.addEventListener('pointerdown', beginToolbarDrag)
document.addEventListener('pointermove', moveToolbarDrag)
document.addEventListener('pointerup', finishToolbarDrag)
document.addEventListener('pointercancel', cancelToolbarDrag)
toolbar.addEventListener('lostpointercapture', () => { if (dragging) cancelToolbarDrag() })
toolbar.addEventListener('click', (event) => {
  if (!suppressNextToolbarClick) return
  suppressNextToolbarClick = false
  event.preventDefault()
  event.stopImmediatePropagation()
}, true)

function setTheme(theme) {
  const normalized = theme === 'dark' ? 'dark' : 'light'
  document.documentElement.dataset.theme = normalized
  debugLog('theme applied', { theme: normalized })
  return normalized
}
function setContent(json) {
  try {
    const parsed = typeof json === 'string' ? JSON.parse(json) : json
    if (!parsed || typeof parsed !== 'object' || parsed.type !== 'doc') {
      throw new TypeError('Ожидался Tiptap JSON-документ с type="doc".')
    }

    // Loading an existing file must not be reported as a new user edit.
    // Tiptap 3 emits update by default for setContent, so disable it here.
    editor.commands.setContent(parsed, { emitUpdate: false, errorOnInvalidContent: true })
    debugLog('document content loaded', { contentNodes: parsed.content?.length ?? 0 })
    updateToolbar()
    return true
  } catch (error) {
    console.error('[NoteEditor] document load failed', error)
    return false
  }
}
function insertImage(src, alt = '') {
  if (!src || typeof src !== 'string') { debugLog('image insertion rejected', { reason: 'empty or invalid src' }); return false }
  const result = editor.chain().focus().setImage({ src, alt, width: null }).run()
  debugLog('image inserted', { alt, result })
  return result
}

window.noteEditor = {
  setContent,
  getJSON: () => {
    const json = editor.getJSON()
    const imageWidths = collectImageWidths(json)
    debugLog('document JSON requested', {
      serializedLength: JSON.stringify(json).length,
      imageWidths,
    })
    return json
  },
  // Convenience for hosts which prefer to receive a JSON string from InvokeScript.
  // Keep getJSON() unchanged for backward compatibility.
  getJSONString: () => {
    const json = JSON.stringify(editor.getJSON())
    debugLog('document JSON string requested', { serializedLength: json.length })
    return json
  },
  setTheme,
  insertImage,
  setSaved: () => {}, // Compatibility with previous host code.
}

const requestedTheme = new URLSearchParams(window.location.search).get('theme')
setTheme(requestedTheme || 'light')
updateToolbar()
requestAnimationFrame(() => dockToolbar('bottom-right'))
sendToHost({ type: 'editorReady' })
debugLog('editor initialized', { extensions: editor.extensionManager.extensions.map(extension => extension.name) })
