# Tiptap Editor MVP для Avalonia

Локальный WYSIWYG-редактор заметок на Tiptap. После сборки редактор представляет собой **один HTML-файл** со встроенными JS и CSS. Поэтому в рабочем приложении не нужны CDN, интернет, Node.js или npm.

## Возможности MVP

- абзацы;
- заголовки H1–H3;
- жирный, курсив, подчёркнутый и зачёркнутый текст;
- семь цветов текста (красный, жёлтый, зелёный, синий, фиолетовый, оранжевый, охровый) и сброс к цвету текущей темы;
- маркированный и нумерованный списки;
- Undo / Redo;
- вставка изображений через запрос к C#-хосту (файлы хранятся отдельно, в JSON остаётся ссылка);
- передача документа в формате Tiptap JSON;
- установка документа из C#;
- светлая и тёмная темы;
- плавающая панель инструментов с перемещением, фиксацией у углов и сворачиванием;
- собственное контекстное меню по правой кнопке мыши.

Не включены: блоки кода, цитаты, таблицы и серверная часть.

## 1. Сборка редактора

Требуется Node.js LTS и npm только на этапе разработки/сборки.

Откройте терминал в папке `editor-web`:

```bash
npm install
npm run build
```

Результат появится здесь:

```text
editor-web/dist/index.html
```

Это автономная страница: JS и CSS встроены в HTML. В приложение Avalonia нужно копировать именно этот файл.

Для проверки в браузере:

```bash
npm run dev
```

## 2. Подключение к Avalonia

Добавьте WebView:

```bash
dotnet add package Avalonia.Controls.WebView
```

В XAML подключите namespace и разместите `NativeWebView`:

```xml
<Window
    xmlns="https://github.com/avaloniaui"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:controls="clr-namespace:Avalonia.Controls;assembly=Avalonia.Controls.WebView"
    x:Class="MyNotes.Views.NoteEditorView">

    <Grid>
        <controls:NativeWebView x:Name="EditorWebView"
                                NavigationCompleted="EditorWebView_OnNavigationCompleted"
                                WebMessageReceived="EditorWebView_OnWebMessageReceived" />
    </Grid>
</Window>
```

Если ваш пакет/версия Avalonia использует другой XAML namespace для `NativeWebView`, ориентируйтесь на quick start документации Avalonia для установленной версии.

Скопируйте собранный файл `editor-web/dist/index.html` в проект, например:

```text
MyNotes/
  Assets/
    Editor/
      index.html
```

В `.csproj` приложения добавьте:

```xml
<ItemGroup>
  <Content Include="Assets/Editor/index.html">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </Content>
</ItemGroup>
```

Загрузите страницу из кода окна:

```csharp
using Avalonia.Controls;
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace MyNotes.Views;

public partial class NoteEditorView : Window
{
    private const string EmptyDocument =
        """{"type":"doc","content":[{"type":"paragraph"}]}""";

    public NoteEditorView()
    {
        InitializeComponent();

        var editorPath = Path.Combine(
            AppContext.BaseDirectory,
            "Assets", "Editor", "index.html");

        EditorWebView.Navigate(new Uri(editorPath));
    }

    private async void EditorWebView_OnNavigationCompleted(
        object? sender,
        WebViewNavigationCompletedEventArgs e)
    {
        if (!e.IsSuccess)
            return;

        await SetDocumentAsync(EmptyDocument);
    }

    public async Task SetDocumentAsync(string tiptapJson)
    {
        var jsonLiteral = JsonSerializer.Serialize(tiptapJson);
        await EditorWebView.InvokeScript(
            $"window.noteEditor.setContent({jsonLiteral});");
    }

    public async Task<string?> GetDocumentAsync()
    {
        var result = await EditorWebView.InvokeScript(
            "JSON.stringify(window.noteEditor.getJSON());");

        return result;
    }

    private void EditorWebView_OnWebMessageReceived(
        object? sender,
        WebMessageReceivedEventArgs e)
    {
        var message = e.Body;
        System.Diagnostics.Debug.WriteLine(message);
    }
}
```

### Важное замечание о `InvokeScript`

В документации Avalonia `NativeWebView.InvokeScript(string)` принимает JavaScript и возвращает `Task<string?>`. В зависимости от версии пакета и движка формат результата может отличаться. Проверьте `result` в отладчике. Для двустороннего обмена используйте `WebMessageReceived` для JS → C# и `InvokeScript` для C# → JS.

## 3. Что происходит при изменении текста

Редактор вызывает:

```javascript
window.invokeCSharpAction(JSON.stringify({
  type: 'documentChanged',
  document: editor.getJSON()
}));
```

`NativeWebView.WebMessageReceived` получает строку в `e.Body`. Документ — это JSON-дерево Tiptap/ProseMirror. Его можно сохранять в локальный JSON-файл, а позже — передавать серверу.

## 4. Проверка автономности

После `npm run build` откройте `dist/index.html` в браузере без подключения к сети. Если редактор работает, значит JS/CSS встроены в HTML и внешние ресурсы не используются.

На Windows нужен WebView2 Runtime. На macOS используется системный WKWebView. На Linux `NativeWebView` зависит от поддерживаемого WebKit/WPE runtime и системных библиотек — см. Linux prerequisites в документации Avalonia.

Документация:
- https://docs.avaloniaui.net/docs/app-development/embedding-web-content
- https://docs.avaloniaui.net/controls/web/nativewebview

## 5. Темы, плавающая панель и изображения

### Выбор темы из C#

Страница поддерживает `light` и `dark`. Установить тему можно после успешной навигации:

```csharp
private string _editorTheme = "dark"; // или "light"

private async void EditorWebView_OnNavigationCompleted(
    object? sender, WebViewNavigationCompletedEventArgs e)
{
    if (!e.IsSuccess) return;

    var theme = _editorTheme == "dark" ? "dark" : "light";
    var themeJson = JsonSerializer.Serialize(theme);
    await EditorWebView.InvokeScript($"window.noteEditor.setTheme({themeJson});");

    await SetDocumentAsync(EmptyDocument);
}
```

Также тему можно задать при открытии страницы через query string `?theme=dark` или `?theme=light`. Вариант через `InvokeScript` удобнее, если приложение переключает тему без перезагрузки WebView.

### Плавающая панель инструментов

Панель находится поверх страницы, по умолчанию в правом нижнем углу. Все инструменты располагаются в одной горизонтальной строке; если ширины окна недостаточно, строку можно прокручивать по горизонтали. Панель можно перетаскивать за свободную поверхность/промежутки между элементами, но не за кнопки. Медленное перетаскивание оставляет панель на выбранном месте; быстрое движение в сторону угла или отпускание рядом с углом приводит к фиксации в ближайшем углу. Небольшая кнопка справа на панели сворачивает и разворачивает её; при нажатии панель сохраняет положение кнопки относительно указателя. Во время перетаскивания мигающий текстовый курсор скрывается, а курсор мыши меняется на `grabbing`. В светлой и тёмной темах цвет каретки редактора соответствует цвету основного текста.

### Подчёркивание, цвета и контекстное меню

Подчёркивание и цвет текста сохраняются в документе как стандартные Tiptap marks. Цвет можно выбрать через кнопку «A» на панели или через контекстное меню. В палитре есть семь цветов и пункт «Стандартный», который удаляет заданный цвет и возвращает цвет текста, определяемый темой редактора. Правый клик по области редактора открывает встроенное меню с форматированием, стилями абзаца, списками, цветами, отменой/повтором и добавлением фото. Добавление фото по-прежнему отправляет хосту сообщение `requestImage`.

### Добавление изображений из C#

Изображения намеренно не встраиваются в Tiptap JSON как Base64. Кнопка «Фото» отправляет в хост сообщение `{"type":"requestImage"}`. C# должен показать системный диалог, скопировать выбранный файл в отдельную папку приложения и передать редактору абсолютный `file:///` URI.

Пример обработчика для `NoteEditorView : UserControl` (Avalonia 11+, `NativeWebView`):

```csharp
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;

private async void EditorWebView_OnWebMessageReceived(
    object? sender, WebMessageReceivedEventArgs e)
{
    using var message = JsonDocument.Parse(e.Body);
    if (message.RootElement.GetProperty("type").GetString() != "requestImage")
        return;

    var topLevel = TopLevel.GetTopLevel(this);
    if (topLevel is null) return;

    var files = await topLevel.StorageProvider.OpenFilePickerAsync(
        new FilePickerOpenOptions
        {
            Title = "Выберите изображение",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Изображения")
                {
                    Patterns = new[] { "*.png", "*.jpg", "*.jpeg", "*.webp", "*.gif" }
                }
            }
        });

    if (files.Count == 0) return;

    var extension = Path.GetExtension(files[0].Name).ToLowerInvariant();
    var allowed = new[] { ".png", ".jpg", ".jpeg", ".webp", ".gif" };
    if (!allowed.Contains(extension)) return;

    var imageDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MyNotes", "Images");
    Directory.CreateDirectory(imageDirectory);

    var destination = Path.Combine(imageDirectory, $"{Guid.NewGuid():N}{extension}");
    await using (var source = await files[0].OpenReadAsync())
    await using (var target = File.Create(destination))
        await source.CopyToAsync(target);

    var imageUri = new Uri(destination).AbsoluteUri;
    var uriJson = JsonSerializer.Serialize(imageUri);
    await EditorWebView.InvokeScript(
        $"window.noteEditor.insertImage({uriJson});");
}
```

Добавьте `using System.Linq;` для `Contains`. Важно: `file:///` URI сохраняется в атрибуте `src` узла изображения внутри Tiptap JSON; сами байты изображения находятся отдельно в `%LocalAppData%/MyNotes/Images` (Windows) или соответствующем LocalApplicationData каталоге ОС. Не удаляйте эту папку, пока заметки ссылаются на её файлы. При переносе заметки на другой компьютер нужно переносить и связанные файлы изображений, а при удалении заметки — удалять только те изображения, на которые больше никто не ссылается.

**Ограничение локальных URI:** загрузка `file:///` из `file:///.../index.html` зависит от движка WebView и его настроек безопасности. Если конкретная платформа блокирует отображение таких изображений, потребуется отдавать каталог изображений через локальный origin/механизм сопоставления виртуального хоста WebView, а не помещать изображения в JSON.

## 6. Совместимость и проверка

Публичные методы `window.noteEditor.setContent(json)`, `getJSON()`, `setSaved()` и сообщение `documentChanged` сохранены. Добавлены `setTheme(theme)` и `insertImage(src, alt)`. Формат документа остаётся Tiptap JSON; изображения представлены стандартным узлом `image` с `src`-ссылкой.

После обновления зависимостей выполните `npm install` и `npm run build`. Проверьте отдельно: старые JSON-документы без изображений, Undo/Redo, форматирование, переключение обеих тем, перемещение/сворачивание панели, вставку изображения и повторную загрузку сохранённого JSON. В этой версии дополнительно проверены синтаксис `editor.js` и целостность ZIP-архива. Сборку Vite следует выполнить локально командой `npm run build`; установка npm-зависимостей в среде подготовки архива завершилась по тайм-ауту. Автоматическая проверка не заменяет тест на каждой целевой ОС и в реальном Avalonia NativeWebView.


## Отладка и панель инструментов

- Панель можно перетаскивать за любую её область, включая кнопки. Короткое нажатие по кнопке остаётся обычным нажатием; после фактического перемещения команда кнопки не запускается.
- Во время перетаскивания используется контрастный сплошной курсор-рука: тёмный в светлой теме и белый в тёмной.
- Отладочные сообщения редактора выводятся в консоль браузера/WebView с префиксом `[NoteEditor]`. Они включают действия форматирования, смену цвета и темы, загрузку документа, вставку изображения, обмен с C# и перемещение панели.
- `StarterKit` настроен с `underline: false`, поскольку `Underline` подключается отдельно. Это устраняет дублирующую регистрацию расширения `underline`.
