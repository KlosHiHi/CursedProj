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
- изменение ширины вставленного изображения перетаскиванием маркера в правом нижнем углу; ширина сохраняется в атрибуте узла Tiptap, пропорции изображения сохраняются;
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
        var result = await EditorWebView.InvokeScript(
            $"window.noteEditor.setContent({jsonLiteral});");

        if (result is "false" or "\"false\"")
            throw new InvalidDataException("Редактор отклонил документ.");
    }

    public async Task<string?> GetDocumentAsync()
    {
        // Возвращаем объект, а не JSON.stringify(object): WebView2 сам
        // JSON-кодирует результат InvokeScript. Иначе получится двойное кодирование.
        var result = await EditorWebView.InvokeScript(
            "window.noteEditor.getJSON();");

        if (string.IsNullOrWhiteSpace(result) || result == "null")
            return null;

        using var parsed = JsonDocument.Parse(result);
        if (parsed.RootElement.ValueKind != JsonValueKind.Object ||
            !parsed.RootElement.TryGetProperty("type", out var type) ||
            type.ValueKind != JsonValueKind.String || type.GetString() != "doc")
            throw new InvalidDataException("WebView вернул некорректный Tiptap JSON.");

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


## Сохранение размера изображений

После отпускания маркера изменения размера ширина записывается транзакцией непосредственно в документ ProseMirror (`image.attrs.width`). Это не только CSS-изменение: событие `onUpdate` отправляет в Avalonia новое сообщение `documentChanged`, а `window.noteEditor.getJSON()` возвращает атрибут `width` вместе с остальными данными заметки.

Пример узла изображения после изменения размера:

```json
{
  "type": "image",
  "attrs": {
    "src": "file:///.../Images/photo.jpg",
    "alt": "",
    "title": null,
    "width": 480
  }
}
```

При сохранении файла вызывайте `getJSON()` после завершения перетаскивания (то есть после `pointerup`). Если приложение сохраняет документ по сообщению `documentChanged`, оно также получит уже обновлённый `attrs.width`. Не сохраняйте только HTML или исходный список ссылок на изображения: размер является атрибутом Tiptap JSON. В консоли появится сообщение `[NoteEditor] image resized and committed to document` с шириной, которая проверена в состоянии редактора.

Для хостов, которым удобнее получить сериализованную строку, дополнительно доступен `window.noteEditor.getJSONString()`. Существующий `getJSON()` не изменён и остаётся совместимым с прежним кодом.

## Сохранение и открытие JSON-файла заметки

Редактор отдаёт и принимает Tiptap JSON через `getJSON()` и `setContent(json)`. Сам HTML-редактор не открывает системные диалоги и не пишет файлы: это зона Avalonia/C#. Ниже — пример реализации для desktop-приложения. В нём используется `StorageProvider`, чтобы не обращаться напрямую к физическим путям файлов. `OpenFilePickerAsync` и `SaveFilePickerAsync` возвращают `IStorageFile`; чтение/запись выполняются через `OpenReadAsync` / `OpenWriteAsync`.

Добавьте пространства имён:

```csharp
using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
```

Пример методов для View/класса, в котором доступен `EditorWebView` и `TopLevel` (здесь `this` — `UserControl` или `Window`):

```csharp
private async Task SaveDocumentToFileAsync()
{
    // Возвращаем сам объект. На Windows WebView2 InvokeScript сериализует
    // результат в JSON; не оборачивайте getJSON() в JSON.stringify здесь.
    var json = await EditorWebView.InvokeScript(
        "window.noteEditor.getJSON();");

    if (string.IsNullOrWhiteSpace(json) || json == "null")
        throw new InvalidOperationException("Редактор не вернул JSON документа.");

    using (var document = JsonDocument.Parse(json))
    {
        if (document.RootElement.ValueKind != JsonValueKind.Object ||
            !document.RootElement.TryGetProperty("type", out var type) ||
            type.ValueKind != JsonValueKind.String || type.GetString() != "doc")
            throw new InvalidDataException("Редактор вернул некорректный Tiptap JSON.");
    }

    var topLevel = TopLevel.GetTopLevel(this);
    if (topLevel is null)
        throw new InvalidOperationException("Не удалось определить окно приложения.");

    var file = await topLevel.StorageProvider.SaveFilePickerAsync(
        new FilePickerSaveOptions
        {
            Title = "Сохранить заметку",
            SuggestedFileName = "Заметка.json",
            DefaultExtension = "json",
            FileTypeChoices = new[]
            {
                new FilePickerFileType("Tiptap JSON")
                {
                    Patterns = new[] { "*.json" }
                }
            }
        });

    if (file is null)
        return; // Пользователь отменил диалог.

    await using var stream = await file.OpenWriteAsync();
    if (stream.CanSeek)
        stream.SetLength(0); // Гарантируем удаление старого хвоста при перезаписи.

    await using var writer = new StreamWriter(
        stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
        bufferSize: 1024, leaveOpen: true);
    await writer.WriteAsync(json);
    await writer.FlushAsync();
}

private async Task OpenDocumentFromFileAsync()
{
    var topLevel = TopLevel.GetTopLevel(this);
    if (topLevel is null)
        throw new InvalidOperationException("Не удалось определить окно приложения.");

    var files = await topLevel.StorageProvider.OpenFilePickerAsync(
        new FilePickerOpenOptions
        {
            Title = "Открыть заметку",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Tiptap JSON")
                {
                    Patterns = new[] { "*.json" }
                }
            }
        });

    if (files.Count == 0)
        return; // Пользователь отменил диалог.

    string json;
    await using (var stream = await files[0].OpenReadAsync())
    using (var reader = new StreamReader(stream, Encoding.UTF8))
        json = await reader.ReadToEndAsync();

    // Проверяем структуру до передачи содержимого редактору.
    using (var parsed = JsonDocument.Parse(json))
    {
        if (parsed.RootElement.ValueKind != JsonValueKind.Object ||
            !parsed.RootElement.TryGetProperty("type", out var type) ||
            type.ValueKind != JsonValueKind.String ||
            type.GetString() != "doc")
        {
            throw new InvalidDataException("Файл не является Tiptap JSON-документом.");
        }
    }

    var jsonLiteral = JsonSerializer.Serialize(json);
    var loadResult = await EditorWebView.InvokeScript(
        $"window.noteEditor.setContent({jsonLiteral});");

    if (loadResult is "false" or "\"false\"")
        throw new InvalidDataException("Редактор не смог загрузить содержимое файла.");
}
```

`setContent` теперь загружает документ без события `documentChanged` (`emitUpdate: false`): открытие файла не должно восприниматься как новое пользовательское изменение и запускать автосохранение. Некорректный JSON или документ с несовместимыми узлами/marks отклоняется и записывает ошибку в консоль `[NoteEditor]`.

**Ограничение изображений в текущем формате:** узлы `image` хранят абсолютный `file:///...` URI, а файлы изображений лежат отдельно в каталоге приложения. Поэтому JSON-файл надёжно переносит текст и форматирование, но не является самодостаточным архивом: при открытии на другом компьютере или после переноса/удаления папки изображений фотографии могут не отобразиться. Для полноценного переносимого формата рекомендую отдельный `.note`-файл на основе ZIP: `document.json` + каталог `images/`, а в JSON хранить относительные идентификаторы изображений. Это лучше добавить отдельной итерацией, не ломая текущий формат.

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

Панель находится поверх страницы, по умолчанию в правом нижнем углу. Все инструменты располагаются в одной горизонтальной строке; если ширины окна недостаточно, строку можно прокручивать по горизонтали. Панель можно перетаскивать за любую её область, включая кнопки. Короткое нажатие по кнопке остаётся обычным нажатием; после фактического перемещения команда кнопки не запускается. Медленное перетаскивание оставляет панель на выбранном месте; быстрое движение в сторону угла или отпускание рядом с углом приводит к фиксации в ближайшем углу. Небольшая кнопка справа на панели сворачивает и разворачивает её; при изменении размера положение самой кнопки сохраняется, пока это позволяет свободное место окна. Во время перетаскивания мигающий текстовый курсор скрывается, а курсор мыши использует системный `grabbing` без собственного SVG. В светлой и тёмной темах цвет каретки редактора соответствует цвету основного текста.

### Подчёркивание, цвета и контекстное меню

Подчёркивание и цвет текста сохраняются в документе как стандартные Tiptap marks. Цвет можно выбрать через кнопку «A» на панели или через контекстное меню. В палитре есть семь цветов и пункт «Стандартный», который удаляет заданный цвет и возвращает цвет текста, определяемый темой редактора. Правый клик по области редактора открывает встроенное меню с форматированием, стилями абзаца, списками, цветами, отменой/повтором и добавлением фото. Добавление фото по-прежнему отправляет хосту сообщение `requestImage`.

### Добавление изображений из C#

Изображения намеренно не встраиваются в Tiptap JSON как Base64. Кнопка «Фото» отправляет в хост сообщение `{"type":"requestImage"}`. C# должен показать системный диалог, скопировать выбранный файл в отдельную папку приложения и передать редактору абсолютный `file:///` URI. Чтобы изменить размер, щёлкните изображение: вокруг него появится маркер в правом нижнем углу. Перетащите маркер. Изменённая ширина сохранится в JSON как атрибут `width`; исходный файл при этом не меняется, высота вычисляется автоматически по исходным пропорциям.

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

Публичные методы `window.noteEditor.setContent(json)`, `getJSON()`, `setSaved()` и сообщение `documentChanged` сохранены. Добавлены `setTheme(theme)`, `insertImage(src, alt)` и `getJSONString()` (дополнительный метод; `getJSON()` не изменён). Формат документа остаётся Tiptap JSON; изображения представлены стандартным узлом `image` с `src`-ссылкой и числовым атрибутом `width` после изменения размера.

После обновления зависимостей выполните `npm install` и `npm run build`. Проверьте отдельно: старые JSON-документы без изображений, Undo/Redo, форматирование, переключение обеих тем, перемещение/сворачивание панели, вставку изображения и повторную загрузку сохранённого JSON. В этой версии дополнительно проверены синтаксис `editor.js` и целостность ZIP-архива. Сборку Vite следует выполнить локально командой `npm run build`; установка npm-зависимостей в среде подготовки архива завершилась по тайм-ауту. Автоматическая проверка не заменяет тест на каждой целевой ОС и в реальном Avalonia NativeWebView.


## Отладка и панель инструментов

- Панель можно перетаскивать за любую её область, включая кнопки. Короткое нажатие по кнопке остаётся обычным нажатием; после фактического перемещения команда кнопки не запускается.
- Во время перетаскивания используется системный курсор `grabbing`; собственный SVG-курсор отключён.
- Отладочные сообщения редактора выводятся в консоль браузера/WebView с префиксом `[NoteEditor]`. Они включают действия форматирования, смену цвета и темы, загрузку документа, вставку изображения, обмен с C# и перемещение панели.
- `StarterKit` настроен с `underline: false`, поскольку `Underline` подключается отдельно. Это устраняет дублирующую регистрацию расширения `underline`.


### Изменение размера изображений

В редакторе используется расширение `Image`, дополненное атрибутом `width` и NodeView с маркером изменения размера. Отображаемая ширина хранится в Tiptap JSON как `attrs.width`; оригинальный файл на диске не перекодируется и не перезаписывается. В документе остаются `src`, `alt` и `width`, а сами байты изображения — в отдельном файле. Это сохраняет прежнюю схему хранения и не увеличивает JSON заметки за счёт Base64.

Для изменения размера выберите изображение и перетащите маркер в его правом нижнем углу. Сохраняется соотношение сторон; ширина ограничивается доступной шириной редактора. Старые JSON-документы, у которых нет атрибута `width`, продолжают открываться с естественной шириной изображения и ограничением `max-width: 100%`.

### Рекомендации по формату изображений

Рекомендуемый вариант для импорта:

- фотографии: WebP, качество примерно 82–86, с ограничением длинной стороны до 2560 px;
- скриншоты, схемы и изображения с прозрачностью: PNG (либо lossless WebP, если проверена поддержка на всех целевых WebView);
- GIF: сохранять как GIF, если важна анимация; обычная конвертация в JPEG/PNG потеряет анимацию.

Конвертацию лучше выполнять на стороне C# при импорте, до сохранения файла в папку изображений. Редактор при этом получает только URI уже подготовленного файла. Не стоит перекодировать файл при каждом изменении размера в документе: размер отображения — это `width` в JSON, качество и физический размер оригинала от этого не меняются.

Практичная схема: сохранить оригинал или нормализованную копию в каталоге `Images`, назначить уникальное имя, затем вставить URI. Если нужен минимальный размер хранилища, можно удалять исходник после успешной конвертации; если важна возможность повторной обработки, хранить оригинал отдельно. Перед конвертацией следует учитывать EXIF orientation, прозрачность, а также лимит размеров входных файлов.
