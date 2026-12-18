using AndesiteAvaloniaApp.Helpers;
using AndesiteAvaloniaApp.Options;
using AndesiteAvaloniaApp.Services;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using OxideClassLibrary.DTOs;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace AndesiteAvaloniaApp.ViewModels
{
    public class PresentCategory()
    {
        public Guid CategoryId { get; set; }
        public string Name { get; set; } = null!;
        public string IconPath { get; set; } = null!;
        public bool IsSelected { get; set; } = false;
    }

    public partial class MenuViewModel : ViewModelBase
    {
        private static readonly int _menuPanelOpenWidth = 350;
        private static readonly int _menuPanelCloseWidth = 60;
        private static readonly Bitmap? _openImage = ImageHelper.LoadFromResource(new Uri("avares://AndesiteAvaloniaApp/Assets/Icons/andesite-start.png"));
        private static readonly Bitmap _closeImage = ImageHelper.LoadFromResource(new Uri("avares://AndesiteAvaloniaApp/Assets/Icons/andesite-finish.png"));
        public event Action? OnLoadEditor;
        public event Action? OnCloseEditor;
        public Action OnNoteFilter { get; set; } = null!;

        private readonly INoteHelpService _noteHelpService;
        private readonly ILocalDbService _localDbService;


        [ObservableProperty]
        private string _searchCategoryName = "";

        [ObservableProperty]
        private string _searchNoteTitle = "";

        [ObservableProperty]
        private List<PresentCategory> _userCategories = [];

        [ObservableProperty]
        private List<PresentCategory> _filteredCategory = [];

        [ObservableProperty]
        private List<PresentCategory> _selectedCategory = [];

        [ObservableProperty]
        private static bool _isOpen = false;

        [ObservableProperty]
        private static bool _isMainPageOpen = true;

        [ObservableProperty]
        private ViewModelBase _workPage = ServiceLocator.ServiceProvider.GetRequiredService<NoteListViewModel>();

        [ObservableProperty]
        private int _menuPanelWidth = _menuPanelCloseWidth;

        [ObservableProperty]
        private Bitmap? _menuImage = _closeImage;

        public MenuViewModel(INoteHelpService helpService, ILocalDbService localDbService)
        {
            OnLoadEditor += MenuViewModel_OnLoadEditor;
            OnCloseEditor += MenuViewModel_OnCloseEditor;

            _noteHelpService = helpService;
            _localDbService = localDbService;

            var noteEditorService = ServiceLocator.ServiceProvider.GetRequiredService<INoteNavigationService>();
            noteEditorService.OnLoadEditor = OnLoadEditor;
            noteEditorService.OnCloseEditor = OnCloseEditor;
        }

        [RelayCommand]
        private async Task SearchNote()
        {
            _noteHelpService.NoteTitleFilterName = SearchNoteTitle;
            _noteHelpService.FilterNotes();
            ChangeMenuState();
        }

        [RelayCommand]
        private async Task FilterCategory()
        {
            if (String.IsNullOrWhiteSpace(SearchCategoryName))
                FilteredCategory = UserCategories;
            else
                FilteredCategory = [.. UserCategories.Where(c => c.Name.Contains(SearchCategoryName, StringComparison.CurrentCultureIgnoreCase))];
        }

        [RelayCommand]
        private async Task RefreshCategoryFilter()
        {
            FilteredCategory = UserCategories;
            SearchCategoryName = String.Empty;
            SelectedCategory = [];

            InvokeCategoryFilter();
        }

        [RelayCommand]
        private async Task SelectNoteCategory(object? args)
        {
            try
            {
                if (args is PointerPressedEventArgs e)
                {
                    if (e.Source is ComboBox box)
                    {
                        var selectNote = box.DataContext as PresentCategory;

                        SelectedCategory.Add(selectNote!);
                        InvokeCategoryFilter();
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[{ex.GetType()}] - {ex.Message}, {ex.Data}");
            }
        }

        private void InvokeCategoryFilter()
        {
            var categoryIds = SelectedCategory.Select(c => c.CategoryId).ToList();
            _noteHelpService.SelectedCategories = categoryIds;
            _noteHelpService.FilterNotes();
        }

        [RelayCommand]
        private void ChangeMenuState()
        {
            MenuImage = IsOpen ? _closeImage : _openImage;
            MenuPanelWidth = IsOpen ? _menuPanelCloseWidth : _menuPanelOpenWidth;

            IsOpen = !IsOpen;
        }

        [RelayCommand]
        private void OpenWorkPage(string name)
        {
            var viewModelPathString = $"AndesiteAvaloniaApp.ViewModels.{name}ViewModel";
            var viewModelType = Type.GetType(viewModelPathString);

            if (viewModelType is null)
                return;

            var viewModel = ServiceLocator.ServiceProvider.GetRequiredService(viewModelType) as ViewModelBase ?? null!;
            IsMainPageOpen = false;
            WorkPage = viewModel;
        }

        [RelayCommand]
        private async Task LoadMenuView()
        {
            ConfigurePage();

            await LoadUserCategories();
        }

        private async Task LoadUserCategories()
        {
            var userId = TokenStorage.Instance.GetUserId();
            string url = $"Categories/userId={userId}";

            try
            {
                var response = await HttpClientOption.Client.GetFromJsonAsync<IEnumerable<CategoryDto>>(url);
                if (response is null)
                    return;

                await _localDbService.SyncCategoriesAsync([.. response]);

                UserCategories = [.. response.ToDtos()];
                FilteredCategory = UserCategories;
                _noteHelpService.UserCategories = UserCategories;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[{ex.GetType()}] - {ex.Message}, {ex.Data}");
                await MessageBoxService.ShowSimpleMessageBox("При загрузке категорий произошла ошибка", MsgBoxType.Error);
            }
        }

        private void ConfigurePage()
        {
            MenuImage = _closeImage;
            MenuPanelWidth = _menuPanelCloseWidth;
            IsOpen = false;
            IsMainPageOpen = true;
            WorkPage = ServiceLocator.ServiceProvider.GetRequiredService<NoteListViewModel>();
        }

        private void MenuViewModel_OnCloseEditor()
        {
            WorkPage = ServiceLocator.ServiceProvider.GetRequiredService<NoteListViewModel>();
        }

        private void MenuViewModel_OnLoadEditor()
        {
            WorkPage = ServiceLocator.ServiceProvider.GetRequiredService<NoteRedactorViewModel>();
        }
    }
}
