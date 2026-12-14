using AndesiteAvaloniaApp.Contexts;
using Microsoft.EntityFrameworkCore;
using OxideClassLibrary.DTOs;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AndesiteAvaloniaApp.Services
{

    public interface ILocalDbService
    {
        Task AddAsync(NoteDto noteDto);
        Task DeleteAsync(Guid noteId);
        Task<List<Models.Note>> GetAllNotesAsync();
        Task<List<Models.Category>> GetAllCategoriesAsync();
        Task<Models.Note?> GetByIdAsync(string noteId);
        Task UpdateContentAsync(Guid noteId, string content);
        Task UpdateTitleAsync(Guid noteId, string title);
        Task SyncNotesAsync(List<NoteDto> serverNotes, string type);
        Task SyncCategoriesAsync(List<CategoryDto> categories);
    }

    public class LocalDbService(IDbContextFactory<PotassiumDbContext> contextFactory) : ILocalDbService
    {
        private readonly IDbContextFactory<PotassiumDbContext> _contextFactory = contextFactory;

        public async Task<List<Models.Category>> GetAllCategoriesAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();

            return await context.Categories
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<List<Models.Note>> GetAllNotesAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();

            return await context.Notes
                .Include(n => n.Category)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<Models.Note?> GetByIdAsync(string noteId)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();

            var note = await context.Notes
                .Include(n => n.Category)
                .AsNoTracking()
                .FirstOrDefaultAsync(n => n.NoteId == noteId);

            return note is null ? null : note;
        }

        public async Task AddAsync(NoteDto noteDto)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var categoryId = noteDto.CategoryId?.ToString();

            var note = new Models.Note()
            {
                NoteId = noteDto.NoteId.ToString() ?? Guid.NewGuid().ToString(),
                Title = noteDto.Title,
                Content = "{}",
                CategoryId = categoryId,
                CreationTime = DateTime.UtcNow.ToString(),
                LastChangeTime = DateTime.UtcNow.ToString(),
                IsCommented = 0,
                IsDeleted = 0,
                IsArchived = 0,
            };

            context.Notes.Add(note);

            await context.SaveChangesAsync();
        }

        public async Task UpdateTitleAsync(Guid noteId, string title)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();

            var note = await context.Notes.FirstOrDefaultAsync(n => n.NoteId == noteId.ToString());

            if (note is null)
                return;

            note.Title = title;

            context.Notes.Update(note);
            await context.SaveChangesAsync();
        }

        public async Task UpdateContentAsync(Guid noteId, string content)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var note = await context.Notes.FirstOrDefaultAsync(n => n.NoteId == noteId.ToString());

            if (note is null)
                return;

            note.Content = content;

            context.Notes.Update(note);

            await context.SaveChangesAsync();
        }

        public async Task SyncNotesAsync(List<NoteDto> serverNotes, string type)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();

            var localNotes = await context.Notes.ToDictionaryAsync(n => n.NoteId);

            foreach (var serverNote in serverNotes)
            {
                if (!localNotes.TryGetValue(serverNote.NoteId.ToString(), out var localNote))
                {
                    var categoryId = serverNote.CategoryId?.ToString();
                    context.Notes.Add(new Models.Note
                    {
                        NoteId = serverNote.NoteId.ToString(),
                        Title = serverNote.Title,
                        Content = serverNote.Content,
                        CategoryId = categoryId,
                        CreationTime = serverNote.CreationTime.ToString(),
                        LastChangeTime = serverNote.LastChangeTime.ToString(),
                        IsCommented = serverNote.IsCommented ? 1 : 0,
                        IsDeleted = type == "deleted" ? 1 : 0,
                        IsArchived = type == "archived" ? 1 : 0,
                    });

                    continue;
                }

                if (serverNote.LastChangeTime > DateTime.Parse(localNote.LastChangeTime))
                {
                    localNote.Title = serverNote.Title;
                    localNote.Content = serverNote.Content;

                    localNote.LastChangeTime = serverNote.LastChangeTime.ToString();
                }
            }

            await context.SaveChangesAsync();
        }

        public async Task SyncCategoriesAsync(List<CategoryDto> categories)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var localCategories = await context.Categories.ToDictionaryAsync(n => n.CategoryId);

            foreach (var category in categories)
            {
                if (!localCategories.TryGetValue(category.CategoryId.ToString(), out var localCategory))
                {
                    context.Categories.Add(new Models.Category
                    {
                        CategoryId = category.CategoryId.ToString(),
                        Name = category.Name,
                        IconName = category.IconName,
                    });

                    continue;
                }

                localCategory.Name = category.Name;
                localCategory.IconName = category.IconName;
            }

            await context.SaveChangesAsync();
        }

        public async Task DeleteAsync(Guid noteId)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var note = await context.Notes.FirstOrDefaultAsync(n => n.NoteId == noteId.ToString());

            if (note is null)
                return;

            context.Notes.Remove(note);
            await context.SaveChangesAsync();
        }
    }
}
