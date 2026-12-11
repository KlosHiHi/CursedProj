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

function sendToHost(message) {
  const payload = JSON.stringify(message)
  if (typeof window.invokeCSharpAction === 'function') window.invokeCSharpAction(payload)
}

const editor = new Editor({
  element: document.querySelector('#editor'),
  extensions: [
    StarterKit.configure({
      blockquote: false,
      codeBlock: false,
      italic: false,
      heading: { levels: [1, 2, 3] },
    }),
    Italic,
    Underline,
    TextStyle,
    Color.configure({ types: ['textStyle'] }),
    Image.configure({ inline: false, allowBase64: false }),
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
  if (color === 'default') chain.unsetColor().run()
  else chain.setColor(color).run()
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

// Keep editor selection when toolbar, color palette, or context-menu controls are clicked.
for (const element of [toolbar, colorPopover, contextMenu]) {
  element.addEventListener('mousedown', (event) => {
    if (event.target.closest('button')) event.preventDefault()
  })
}

toolbar.addEventListener('click', (event) => {
  const button = event.target.closest('button[data-action]')
  if (!button || button.disabled) return
  if (button.dataset.action === 'color') {
    if (colorPopover.hidden) openColorPopover(button)
    else closeColorPopover()
    return
  }
  actions[button.dataset.action]?.()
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
  actions[button.dataset.contextAction]?.()
  closeContextMenu()
  updateToolbar()
})

// A custom context menu is shown only over the editor.
document.querySelector('#editor').addEventListener('contextmenu', (event) => {
  event.preventDefault()
  closeColorPopover()
  contextMenu.hidden = false
  const width = contextMenu.offsetWidth
  const height = contextMenu.offsetHeight
  contextMenu.style.left = `${clamp(event.clientX, 8, window.innerWidth - width - 8)}px`
  contextMenu.style.top = `${clamp(event.clientY, 8, window.innerHeight - height - 8)}px`
})

document.addEventListener('pointerdown', (event) => {
  if (!event.target.closest('.color-popover, [data-action="color"]')) closeColorPopover()
  if (!event.target.closest('.editor-context-menu') && !event.target.closest('#editor')) closeContextMenu()
})
document.addEventListener('keydown', (event) => {
  if (event.key === 'Escape') { closeColorPopover(); closeContextMenu() }
})
window.addEventListener('resize', () => { closeColorPopover(); closeContextMenu() })

// Floating toolbar: slow drags remain free; deliberate fast/near-corner drags snap.
let dragging = false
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
  if (nearCorner || fastTowardCorner) dockToolbar(nearest.name)
  else {
    toolbarShell.dataset.dock = 'free'
    setToolbarPosition(rect.left, rect.top)
  }
}

toggleButton.addEventListener('click', (event) => {
  // Keep the toggle itself under the pointer when the toolbar changes width.
  const before = toggleButton.getBoundingClientRect()
  const pointerOffsetX = event.clientX - before.left
  const pointerOffsetY = event.clientY - before.top
  toolbarShell.classList.toggle('is-collapsed')
  const expanded = !toolbarShell.classList.contains('is-collapsed')
  toggleButton.setAttribute('aria-expanded', String(expanded))
  toggleButton.setAttribute('aria-label', expanded ? 'Свернуть панель' : 'Развернуть панель')
  toggleButton.title = expanded ? 'Свернуть панель' : 'Развернуть панель'
  toggleButton.textContent = expanded ? '›' : '‹'
  requestAnimationFrame(() => {
    const shellRect = toolbarShell.getBoundingClientRect()
    const buttonRect = toggleButton.getBoundingClientRect()
    const buttonOffsetX = buttonRect.left - shellRect.left
    const buttonOffsetY = buttonRect.top - shellRect.top
    toolbarShell.dataset.dock = 'free'
    setToolbarPosition(event.clientX - buttonOffsetX - pointerOffsetX, event.clientY - buttonOffsetY - pointerOffsetY)
  })
})

toolbar.addEventListener('pointerdown', (event) => {
  if (event.button !== 0 || event.target.closest('button')) return
  event.preventDefault()
  dragging = true
  document.documentElement.classList.add('is-toolbar-dragging')
  startX = lastX = event.clientX
  startY = lastY = event.clientY
  lastTime = performance.now()
  velocity = 0
  velocityX = velocityY = 0
  const rect = toolbarShell.getBoundingClientRect()
  dragOffsetX = event.clientX - rect.left
  dragOffsetY = event.clientY - rect.top
  toolbar.setPointerCapture(event.pointerId)
})
toolbar.addEventListener('pointermove', (event) => {
  if (!dragging) return
  const now = performance.now()
  const elapsed = Math.max(1, now - lastTime)
  velocityX = (event.clientX - lastX) / elapsed
  velocityY = (event.clientY - lastY) / elapsed
  velocity = Math.hypot(velocityX, velocityY)
  lastX = event.clientX
  lastY = event.clientY
  lastTime = now
  if (Math.abs(event.clientX - startX) + Math.abs(event.clientY - startY) > 3)
    setToolbarPosition(event.clientX - dragOffsetX, event.clientY - dragOffsetY)
})
toolbar.addEventListener('pointerup', () => {
  if (!dragging) return
  dragging = false
  document.documentElement.classList.remove('is-toolbar-dragging')
  const rect = toolbarShell.getBoundingClientRect()
  if (Math.abs(rect.left - (startX - dragOffsetX)) + Math.abs(rect.top - (startY - dragOffsetY)) > 3)
    snapOrKeepPosition()
})
function cancelToolbarDrag() {
  dragging = false
  document.documentElement.classList.remove('is-toolbar-dragging')
}
toolbar.addEventListener('pointercancel', cancelToolbarDrag)
toolbar.addEventListener('lostpointercapture', cancelToolbarDrag)
window.addEventListener('resize', () => {
  const dock = toolbarShell.dataset.dock || 'bottom-right'
  if (dock === 'free') {
    const rect = toolbarShell.getBoundingClientRect()
    setToolbarPosition(rect.left, rect.top)
  } else dockToolbar(dock)
})

function setTheme(theme) {
  const normalized = theme === 'dark' ? 'dark' : 'light'
  document.documentElement.dataset.theme = normalized
  return normalized
}
function setContent(json) {
  const parsed = typeof json === 'string' ? JSON.parse(json) : json
  editor.commands.setContent(parsed)
  updateToolbar()
}
function insertImage(src, alt = '') {
  if (!src || typeof src !== 'string') return false
  return editor.chain().focus().setImage({ src, alt }).run()
}

window.noteEditor = {
  setContent,
  getJSON: () => editor.getJSON(),
  setTheme,
  insertImage,
  setSaved: () => {}, // Compatibility with previous host code.
}

const requestedTheme = new URLSearchParams(window.location.search).get('theme')
setTheme(requestedTheme || 'light')
updateToolbar()
requestAnimationFrame(() => dockToolbar('bottom-right'))
sendToHost({ type: 'editorReady' })
