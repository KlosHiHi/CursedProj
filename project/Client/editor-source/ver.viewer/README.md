# Tiptap Note Viewer для Avalonia

Отдельная автономная страница **только для просмотра** заметок в формате Tiptap JSON. Редакторская часть из проекта удалена: здесь нет панели инструментов, контекстного меню, команд редактирования, вставки изображений или изменения их размера.

## Возможности

- отображение абзацев, заголовков H1–H3 и маркированных/нумерованных списков;
- отображение жирного, курсивного, подчёркнутого и зачёркнутого текста;
- отображение цветов текста;
- отображение изображений по URI из `attrs.src` и сохранённой ширины `attrs.width`;
- светлая и тёмная темы;
- выделение и копирование текста;
- закреплённое внизу окна предупреждение: «Вы просматриваете запись в режиме зрителя. Редактирование недоступно.»
- API для загрузки Tiptap JSON из C#.

## 1. Сборка

Требуется Node.js LTS и npm на этапе разработки/сборки.

В терминале откройте `viewer-web` и выполните:

```bash
npm install
npm run build
```

Результат:

```text
viewer-web/dist/viewer.html
```

Сборка настроена на одну HTML-страницу. Плагин `vite-plugin-singlefile` встраивает JavaScript и CSS в HTML. В готовой странице не должно оставаться внешних запросов к `/src/viewer.js`, CSS-файлам, CDN или другим ресурсам приложения.

**Важно:** для Avalonia используйте именно `dist/viewer.html`, а не исходный `viewer.html` из папки проекта. Исходная страница ссылается на исходный JS-модуль и предназначена для Vite dev-сервера; готовая страница после сборки автономна.

## 2. Подключение к Avalonia

Добавьте `Avalonia.Controls.WebView` и разместите `NativeWebView` в представлении. Скопируйте собранный файл, например, в `Assets/Viewer/viewer.html`:

```xml
<controls:NativeWebView x:Name="ViewerWebView"
                        NavigationCompleted="ViewerWebView_OnNavigationCompleted"
                        WebMessageReceived="ViewerWebView_OnWebMessageReceived" />
```

В `.csproj`:

```xml
<ItemGroup>
  <Content Include="Assets/Viewer/viewer.html">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </Content>
</ItemGroup>
```

Откройте страницу:

```csharp
var viewerPath = Path.Combine(
    AppContext.BaseDirectory,
    "Assets", "Viewer", "viewer.html");

ViewerWebView.Navigate(new Uri(viewerPath));
```

## 3. Загрузка заметки

Передавайте данные только после получения сообщения `viewerReady`. Пример метода загрузки, если `tiptapJson` — строка с JSON:

```csharp
private async Task SetDocumentAsync(string tiptapJson)
{
    var jsonLiteral = JsonSerializer.Serialize(tiptapJson);
    var result = await ViewerWebView.InvokeScript(
        $"window.noteViewer.setContent({jsonLiteral});");

    if (result is "false" or "\"false\"")
        throw new InvalidDataException("Просмотрщик не смог загрузить документ.");
}
```

Ожидается Tiptap-документ с корневым типом `doc`, например:

```json
{
  "type": "doc",
  "content": [
    {
      "type": "paragraph",
      "content": [
        { "type": "text", "text": "Текст заметки" }
      ]
    }
  ]
}
```

Страница отправляет в C# сообщение:

```json
{ "type": "viewerReady" }
```

Обработайте его в `WebMessageReceived` и вызовите `SetDocumentAsync` для выбранной записи. Не ориентируйтесь только на `NavigationCompleted`: загрузка документа должна происходить после готовности JavaScript API `window.noteViewer`.

## 4. API страницы

- `window.noteViewer.setContent(json)` — загружает Tiptap JSON-объект или JSON-строку, возвращает `true` или `false`.
- `window.noteViewer.setTheme('light' | 'dark')` — устанавливает тему.
- `window.noteViewer.getJSON()` — возвращает текущий документ.
- `window.noteViewer.getJSONString()` — возвращает текущий документ как JSON-строку.

API намеренно не содержит `insertImage`, команд форматирования или включения редактирования. Экземпляр Tiptap создаётся с `editable: false`.

## 5. Изображения и CORS

В Tiptap JSON изображения остаются отдельными узлами с `attrs.src` (URI файла) и необязательным `attrs.width`. Сами файлы не встраиваются в JSON.

Сборка viewer устраняет запросы к отдельным JS/CSS-ресурсам страницы: в Avalonia нужно открывать собранный `dist/viewer.html`, а не исходный HTML. Это устраняет типичную причину ошибок CORS, когда WebView пытается загрузить `/src/viewer.js` с `file://` или `origin null`.

При этом **доступ к самим изображениям `file:///...` — отдельный вопрос**. Некоторые движки WebView блокируют локальные изображения из-за ограничений локального origin. Если в консоли ошибка относится к `img src="file:///..."`, а не к JS/CSS страницы, потребуется отдавать каталог изображений через локальный HTTP origin или настроить поддерживаемое конкретным WebView сопоставление локального каталога с виртуальным хостом. Не меняйте Tiptap JSON на Base64 только ради обхода этой политики.

Для диагностики в консоли используются сообщения с префиксом `[NoteViewer]`. Ошибки загрузки/исполнения ресурсов и необработанные Promise-ошибки дополнительно выводятся в консоль.

## 6. Ограничения

- Просмотрщик не редактирует заметки и не отправляет `documentChanged`.
- Нет панели инструментов, контекстного меню, Undo/Redo, вставки изображений и UI изменения размера.
- Поддерживаются форматирования и узлы, перечисленные в разделе «Возможности». Неизвестные расширения Tiptap требуют добавления соответствующих read-only расширений.
- Файлы изображений должны существовать и быть доступны WebView по URI из JSON.
