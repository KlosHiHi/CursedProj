using OxideClassLibrary.DTOs;
using System;
using System.Threading.Tasks;

namespace AndesiteAvaloniaApp.Services
{
    public interface ILocalNoteNavigationService
    {
        NoteDto? Note { get; set; }
        Action OnCloseEditor { get; set; }
        Action OnLoadEditor { get; set; }

        Task CloseEditorPage();
        void OpenEditorPage(NoteDto note);
    }

    public class LocalNoteNavigationService : ILocalNoteNavigationService
    {
        public Action OnLoadEditor { get; set; } = null!;
        public Action OnCloseEditor { get; set; } = null!;
        public NoteDto? Note { get; set; }

        public void OpenEditorPage(NoteDto note)
        {
            Note = note;
            OnLoadEditor?.Invoke();
        }

        public async Task CloseEditorPage()
        {
            OnCloseEditor?.Invoke();
        }
    }
}
