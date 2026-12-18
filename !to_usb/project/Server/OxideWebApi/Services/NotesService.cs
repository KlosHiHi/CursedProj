using Microsoft.EntityFrameworkCore;
using OxideClassLibrary.DTOs;
using OxideClassLibrary.Models;
using OxideWebApi.Contexts;
using System.Diagnostics;

namespace OxideWebApi.Services
{
    public enum NoteState
    {
        Activate,
        Archive,
        Trash,
        ChangeComment,
    }

    public enum NoteChangeType
    {
        Title,
        Content,
    }

    public enum UserClearType
    {
        Viewers,
        Admins,
        All,
    }

    public interface INotesService
    {
        Task<bool?> ChangeNoteCategoryAsync(Guid? noteid, Guid? categoryid, bool isClear);
        Task<bool?> ChangeNoteState(Guid? noteid, NoteState state);
        Task<bool?> ChangeRoleAsync(Guid? userid, Guid? noteid, string? newRole);
        Task<bool?> DeleteNoteAsync(Guid? noteid);
        Task<IEnumerable<NoteDto>> GetActiveNotesAsync(Guid? id);
        Task<IEnumerable<NoteDto>> GetArchiveNotesAsync(Guid? id);
        Task<NoteDto?> GetNoteAsync(Guid? userid, Guid? noteid);
        Task<IEnumerable<NoteDto>> GetTrashNotesAsync(Guid? id);
        Task<bool?> ClearUserList(Guid? noteid, string userType);
        Task<bool> IsNoteExistsAsync(Guid? noteid);
        Task<NoteDto?> PostNoteAsync(NewNote newNote);
        Task<bool?> PutNoteAsync(Guid? noteid, string insertValue, NoteChangeType changeType);
    }

    public class NotesService(OxideDbContext context) : INotesService
    {
        private readonly static string _ownerRoleName = "owner";
        private readonly static string _noneRoleName = "none";
        private readonly static string _ownerRole = "Владелец";
        private readonly static string _adminRole = "Администратор";
        private readonly static string _viewerRole = "Зритель";

        private readonly OxideDbContext _context = context;

        public async Task<IEnumerable<NoteDto>> GetActiveNotesAsync(Guid? id)
        {
            var activeNotes = await _context.UserNotes
                .Include(un => un.Note)
                .Where(un => un.UserId == id
                    && !un.Note.IsArhived
                    && !un.Note.IsDeleted)
                .Select(un => new NoteDto
                {
                    NoteId = un.Note.NoteId,
                    Title = un.Note.Title,
                    Content = un.Note.Content,
                    Role = un.Role,
                    CategoryId = un.Note.CategoryId,
                    IsCommented = un.Note.IsCommented,
                    CreationTime = un.Note.CreationTime,
                    LastChangeTime = un.Note.LastChangeTime,
                })
                .ToListAsync();

            return activeNotes;
        }

        public async Task<IEnumerable<NoteDto>> GetArchiveNotesAsync(Guid? id)
        {
            var archiveNotes = await _context.UserNotes
                .Include(un => un.Note)
                .Where(un => un.UserId == id
                    && un.Note.IsArhived)
                .Select(un => new NoteDto
                {
                    NoteId = un.Note.NoteId,
                    Title = un.Note.Title,
                    Content = un.Note.Content,
                    Role = un.Role,
                    CategoryId = un.Note.CategoryId,
                    IsCommented = un.Note.IsCommented,
                    CreationTime = un.Note.CreationTime,
                    LastChangeTime = un.Note.LastChangeTime,
                })
                .ToListAsync();

            return archiveNotes;
        }

        public async Task<IEnumerable<NoteDto>> GetTrashNotesAsync(Guid? id)
        {
            var trashNotes = await _context.UserNotes
                .Include(un => un.Note)
                .Where(un => un.UserId == id
                    && un.Note.IsDeleted)
                .Select(un => new NoteDto
                {
                    NoteId = un.Note.NoteId,
                    Title = un.Note.Title,
                    Content = un.Note.Content,
                    Role = un.Role,
                    CategoryId = un.Note.CategoryId,
                    IsCommented = un.Note.IsCommented,
                    CreationTime = un.Note.CreationTime,
                    LastChangeTime = un.Note.LastChangeTime,
                })
                .ToListAsync();

            return trashNotes;
        }

        public async Task<NoteDto?> GetNoteAsync(Guid? userid, Guid? noteid)
        {
            var userNote = await _context.UserNotes
                .FirstOrDefaultAsync(un => un.UserId == userid && un.NoteId == noteid);

            if (userNote is null)
                return null;

            var note = await _context.Notes
                .FindAsync(userNote.NoteId);

            if (note is null)
                return null;

            var noteDto = new NoteDto
            {
                NoteId = note.NoteId,
                Title = note.Title,
                Content = note.Content,
                CategoryId = note.CategoryId,
                CreationTime = note.CreationTime,
                LastChangeTime = note.LastChangeTime,
                IsCommented = note.IsCommented,
                Role = userNote.Role,
            };

            return noteDto;
        }

        public async Task<bool?> ClearUserList(Guid? noteid, string userType)
        {
            var userNotes = await _context.UserNotes
                .Where(un => un.NoteId == noteid && un.Role != _ownerRole)
                .ToListAsync();

            var deletedUsers = new List<UserNote>();

            if (userNotes is null)
                return null;

            switch (userType)
            {
                case "viewers":
                    deletedUsers = [.. userNotes.Where(un => un.Role == _viewerRole)];
                    break;

                case "admins":
                    deletedUsers = [.. userNotes.Where(un => un.Role == _adminRole)];
                    break;

                case "all":
                    deletedUsers = userNotes;
                    break;

                default:
                    return false;
            }

            _context.UserNotes.RemoveRange(deletedUsers);

            try
            {
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex.Message);
                return false;
            }
        }

        public async Task<bool?> PutNoteAsync(Guid? noteid, string insertValue, NoteChangeType changeType)
        {
            var note = await _context.Notes.FindAsync(noteid);

            if (note is null)
                return null;

            switch (changeType)
            {
                case NoteChangeType.Title:
                    note.Title = insertValue;
                    break;

                case NoteChangeType.Content:
                    note.Content = insertValue;
                    break;
            }

            note.LastChangeTime = DateTime.UtcNow;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await IsNoteExistsAsync(noteid))
                    return false;
                else
                    throw;
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex.Message);
                return false;
            }

            return true;
        }

        public async Task<bool?> ChangeNoteCategoryAsync(Guid? noteid, Guid? categoryid, bool isClear)
        {
            var note = await _context.Notes.FindAsync(noteid);

            if (note is null)
                return null;

            if (isClear)
                note.CategoryId = null;
            else
            {
                var category = await _context.Categories
                    .FirstOrDefaultAsync(c => c.CategoryId == categoryid);

                if (category is null)
                    return null;

                note.CategoryId = categoryid;
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await IsNoteExistsAsync(noteid))
                    return false;
                else
                    throw;
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex.Message);
                return false;
            }

            return true;
        }

        public async Task<NoteDto?> PostNoteAsync(NewNote newNote)
        {
            var note = new Note()
            {
                NoteId = new Guid(),
                Title = newNote.Title,
                Content = "{}",
                CategoryId = newNote.CategoryId ?? null,
                CreationTime = DateTime.UtcNow,
                LastChangeTime = DateTime.UtcNow,
            };

            _context.Notes.Add(note);

            try
            {
                await _context.SaveChangesAsync();

                var userNote = new UserNote()
                {
                    UserId = newNote.UserId,
                    NoteId = note.NoteId,
                    Role = _ownerRole,
                };

                _context.UserNotes.Add(userNote);

                await _context.SaveChangesAsync();
                return await GetNoteAsync(newNote.UserId, note.NoteId);
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex.Message);
                return null;
            }
        }

        public async Task<bool?> ChangeRoleAsync(Guid? userid, Guid? noteid, string? newRole)
        {
            var userNote = await _context.UserNotes
                .Include(un => un.Note)
                .FirstOrDefaultAsync(un => un.UserId == userid && un.NoteId == noteid);

            var role = newRole switch
            {
                "owner" => _ownerRole,
                "admin" => _adminRole,
                "viewer" => _viewerRole,
                _ => throw new InvalidDataException()
            };

            try
            {
                if (newRole == _ownerRoleName)
                {
                    var oldOwner = await _context.UserNotes
                        .Include(un => un.Note)
                        .FirstOrDefaultAsync(un => un.NoteId == noteid && un.Role == _ownerRole);

                    if (oldOwner is null)
                        return false;

                    oldOwner.Note.CategoryId = null;
                    oldOwner.Role = _adminRole;
                }

                if (userNote is null)
                {
                    var newUserNote = new UserNote()
                    {
                        UserId = (Guid)userid!,
                        NoteId = (Guid)noteid!,
                        Role = role
                    };

                    _context.UserNotes.Add(newUserNote);
                }
                else
                {
                    if (userNote.Role == _ownerRole)
                        return false;

                    if (userNote.Note.IsArhived || userNote.Note.IsDeleted)
                        return false;

                    if (newRole == _noneRoleName)
                        _context.UserNotes.Remove(userNote);
                    else
                        userNote.Role = role;
                }

                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex.Message);
                return false;
            }
        }

        public async Task<bool?> ChangeNoteState(Guid? noteid, NoteState state)
        {
            var note = await _context.Notes.FindAsync(noteid);

            if (note is null)
                return null;

            switch (state)
            {
                case NoteState.Activate:
                    note.IsCommented = false;
                    note.IsDeleted = false;
                    note.IsArhived = false;

                    note.LastChangeTime = DateTime.UtcNow;
                    break;

                case NoteState.Archive:
                    note.IsCommented = false;
                    note.IsArhived = true;

                    note.LastChangeTime = DateTime.UtcNow;
                    break;

                case NoteState.Trash:
                    note.IsCommented = false;
                    note.IsArhived = false;
                    note.IsDeleted = true;

                    note.CategoryId = null;

                    note.LastChangeTime = DateTime.UtcNow;
                    break;

                case NoteState.ChangeComment:
                    if (note.IsCommented)
                    {
                        var comments = await _context.Comments
                            .Where(c => c.NoteId == noteid)
                            .ToListAsync();

                        _context.RemoveRange(comments);
                    }
                    note.IsCommented = !note.IsCommented;
                    break;
            }

            try
            {
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex.Message);
                return false;
            }
        }

        public async Task<bool?> DeleteNoteAsync(Guid? noteid)
        {
            var note = await _context.Notes.FindAsync(noteid);

            if (note is null)
                return null;

            if (!note.IsDeleted)
                return false;

            var userNotes = await _context.UserNotes
                .FirstOrDefaultAsync(un => un.NoteId == noteid);

            try
            {
                _context.UserNotes.RemoveRange(userNotes!);
                await _context.SaveChangesAsync();

                _context.Notes.Remove(note);
                await _context.SaveChangesAsync();

                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex.Message);
                return false;
            }
        }

        public async Task<bool> IsNoteExistsAsync(Guid? noteid)
            => await _context.Notes.AnyAsync(e => e.NoteId == noteid);

    }
}
