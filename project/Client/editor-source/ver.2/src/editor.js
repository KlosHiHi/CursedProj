import { Editor } from '@tiptap/core'
import StarterKit from '@tiptap/starter-kit'
import Italic from '@tiptap/extension-italic'
import Placeholder from '@tiptap/extension-placeholder'
import './style.css'

const toolbar = document.querySelector('.toolbar')

const editor = new Editor({
  element: document.querySelector('#editor'),
  extensions: [
    StarterKit.configure({
      blockquote: false,
      codeBlock: false,
      italic: false,
      heading: { levels: [1, 2, 3] },
    }),
    // Подключаем курсив явно, чтобы исключить неоднозначность конфигурации StarterKit.
    Italic,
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

function sendToHost(message) {
  const payload = JSON.stringify(message)
  if (typeof window.invokeCSharpAction === 'function') {
    window.invokeCSharpAction(payload)
  }
}

const actions = {
  bold: () => editor.chain().focus().toggleBold().run(),
  italic: () => editor.chain().focus().toggleItalic().run(),
  strike: () => editor.chain().focus().toggleStrike().run(),
  paragraph: () => editor.chain().focus().setParagraph().run(),
  h1: () => editor.chain().focus().toggleHeading({ level: 1 }).run(),
  h2: () => editor.chain().focus().toggleHeading({ level: 2 }).run(),
  h3: () => editor.chain().focus().toggleHeading({ level: 3 }).run(),
  bulletList: () => editor.chain().focus().toggleBulletList().run(),
  orderedList: () => editor.chain().focus().toggleOrderedList().run(),
  undo: () => editor.chain().focus().undo().run(),
  redo: () => editor.chain().focus().redo().run(),
}

function updateToolbar() {
  if (!editor || !toolbar) return

  const undoButton = toolbar.querySelector('[data-action="undo"]')
  const redoButton = toolbar.querySelector('[data-action="redo"]')

  if (undoButton) undoButton.disabled = !editor.can().undo()
  if (redoButton) redoButton.disabled = !editor.can().redo()

  const activeActions = {
    bold: editor.isActive('bold'),
    italic: editor.isActive('italic'),
    strike: editor.isActive('strike'),
    paragraph: editor.isActive('paragraph'),
    h1: editor.isActive('heading', { level: 1 }),
    h2: editor.isActive('heading', { level: 2 }),
    h3: editor.isActive('heading', { level: 3 }),
    bulletList: editor.isActive('bulletList'),
    orderedList: editor.isActive('orderedList'),
  }

  for (const [action, active] of Object.entries(activeActions)) {
    const button = toolbar.querySelector(`[data-action="${action}"]`)
    if (!button) continue
    button.classList.toggle('is-active', active)
    button.setAttribute('aria-pressed', String(active))
  }
}

// Не даём кнопке забрать фокус у редактора до выполнения команды:
// это сохраняет текущее выделение текста при нажатии на форматирование.
toolbar.addEventListener('mousedown', (event) => {
  if (event.target.closest('button[data-action]')) event.preventDefault()
})

toolbar.addEventListener('click', (event) => {
  const button = event.target.closest('button[data-action]')
  if (!button || button.disabled) return
  actions[button.dataset.action]?.()
  updateToolbar()
})

// Отключаем встроенное контекстное меню браузера во всём редакторе.
document.addEventListener('contextmenu', (event) => {
  event.preventDefault()
})

function setContent(json) {
  const parsed = typeof json === 'string' ? JSON.parse(json) : json
  editor.commands.setContent(parsed)
  updateToolbar()
}

window.noteEditor = {
  setContent,
  getJSON: () => editor.getJSON(),
  // Оставлено для совместимости с прежним C#-кодом. Статусная строка удалена из UI.
  setSaved: () => {},
}

updateToolbar()
sendToHost({ type: 'editorReady' })
