import { Editor } from '@tiptap/core'
import StarterKit from '@tiptap/starter-kit'
import Italic from '@tiptap/extension-italic'
import Underline from '@tiptap/extension-underline'
import { TextStyle } from '@tiptap/extension-text-style'
import { Color } from '@tiptap/extension-color'
import Image from '@tiptap/extension-image'
import './viewer.css'

function debugLog(event, details = {}) {
  console.info(`[NoteViewer] ${event}`, details)
}

function sendToHost(message) {
  try {
    if (typeof window.invokeCSharpAction === 'function') {
      window.invokeCSharpAction(JSON.stringify(message))
    }
  } catch (error) {
    console.error('[NoteViewer] failed to notify host', error)
  }
}

// Keep image dimensions compatible with documents created by the editor.
// This extension only renders attrs.width and does not expose editing controls.
const ViewerImage = Image.extend({
  addAttributes() {
    return {
      ...this.parent?.(),
      width: {
        default: null,
        parseHTML: element => {
          const raw = element.getAttribute('width') || element.style?.width || ''
          const value = Number.parseFloat(raw)
          return Number.isFinite(value) && value > 0 ? Math.round(value) : null
        },
        renderHTML: attributes => attributes.width
          ? { width: String(Math.round(attributes.width)) }
          : {},
      },
    }
  },
})

const viewerElement = document.querySelector('#viewer')
if (!viewerElement) {
  throw new Error('Не найден контейнер #viewer.')
}

const editor = new Editor({
  element: viewerElement,
  editable: false,
  extensions: [
    StarterKit.configure({
      blockquote: false,
      codeBlock: false,
      italic: false,
      underline: false,
      heading: { levels: [1, 2, 3] },
    }),
    Italic,
    Underline,
    TextStyle,
    Color.configure({ types: ['textStyle'] }),
    ViewerImage.configure({ inline: false, allowBase64: false }),
  ],
  content: { type: 'doc', content: [{ type: 'paragraph' }] },
})

function setContent(json) {
  try {
    const parsed = typeof json === 'string' ? JSON.parse(json) : json
    if (!parsed || typeof parsed !== 'object' || parsed.type !== 'doc') {
      throw new TypeError('Ожидался Tiptap JSON-документ с type="doc".')
    }

    editor.commands.setContent(parsed, {
      emitUpdate: false,
      errorOnInvalidContent: true,
    })
    debugLog('document loaded', { contentNodes: parsed.content?.length ?? 0 })
    return true
  } catch (error) {
    console.error('[NoteViewer] document load failed', error)
    return false
  }
}

function setTheme(theme) {
  const normalized = theme === 'dark' ? 'dark' : 'light'
  document.documentElement.dataset.theme = normalized
  debugLog('theme applied', { theme: normalized })
  return normalized
}

// The public surface intentionally contains no editing or image-insertion API.
window.noteViewer = Object.freeze({
  setContent,
  setTheme,
  getJSON: () => editor.getJSON(),
  getJSONString: () => JSON.stringify(editor.getJSON()),
})

editor.setEditable(false)
setTheme(new URLSearchParams(window.location.search).get('theme') || 'light')

window.addEventListener('error', event => {
  console.error('[NoteViewer] resource/runtime error', {
    message: event.message,
    source: event.filename,
    line: event.lineno,
    column: event.colno,
  })
})
window.addEventListener('unhandledrejection', event => {
  console.error('[NoteViewer] unhandled promise rejection', event.reason)
})

sendToHost({ type: 'viewerReady' })
debugLog('viewer initialized', { editable: editor.isEditable })
