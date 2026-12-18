using AndesiteAvaloniaApp.Models;
using Microsoft.EntityFrameworkCore;

namespace AndesiteAvaloniaApp.Contexts
{
    public partial class PotassiumDbContext(DbContextOptions<PotassiumDbContext> options) : DbContext(options)
    {
        public virtual DbSet<AppMetadatum> AppMetadata { get; set; }
        public virtual DbSet<Category> Categories { get; set; }
        public virtual DbSet<Draft> Drafts { get; set; }
        public virtual DbSet<Note> Notes { get; set; }
        public virtual DbSet<Setting> Settings { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<AppMetadatum>(entity =>
            {
                entity.HasKey(e => e.Key);

                entity.ToTable("__AppMetadata");
            });

            modelBuilder.Entity<Category>(entity =>
            {
                entity.ToTable("category");

                entity.Property(e => e.CategoryId).HasColumnName("category_id");
                entity.Property(e => e.IconName)
                    .HasDefaultValue("default")
                    .HasColumnName("icon_name");
                entity.Property(e => e.Name).HasColumnName("name");
            });

            modelBuilder.Entity<Draft>(entity =>
            {
                entity.ToTable("draft");

                entity.HasIndex(e => e.CategoryId, "idx_draft_category");

                entity.Property(e => e.DraftId).HasColumnName("draft_id");
                entity.Property(e => e.CategoryId)
                    .HasDefaultValueSql("NULL")
                    .HasColumnName("category_id");
                entity.Property(e => e.CreationTime)
                    .HasDefaultValueSql("CURRENT_TIMESTAMP")
                    .HasColumnName("creation_time");
                entity.Property(e => e.IsArchived).HasColumnName("is_archived");
                entity.Property(e => e.IsDeleted).HasColumnName("is_deleted");
                entity.Property(e => e.LastChangeTime)
                    .HasDefaultValueSql("CURRENT_TIMESTAMP")
                    .HasColumnName("last_change_time");
                entity.Property(e => e.Title).HasColumnName("title");

                entity.HasOne(d => d.Category).WithMany(p => p.Drafts).HasForeignKey(d => d.CategoryId);
            });

            modelBuilder.Entity<Note>(entity =>
            {
                entity.ToTable("note");

                entity.HasIndex(e => e.CategoryId, "idx_note_category");

                entity.Property(e => e.NoteId).HasColumnName("note_id");
                entity.Property(e => e.CategoryId)
                    .HasDefaultValueSql("NULL")
                    .HasColumnName("category_id");
                entity.Property(e => e.Content).HasColumnName("content");
                entity.Property(e => e.CreationTime)
                    .HasDefaultValueSql("CURRENT_TIMESTAMP")
                    .HasColumnName("creation_time");
                entity.Property(e => e.IsArchived).HasColumnName("is_archived");
                entity.Property(e => e.IsCommented).HasColumnName("is_commented");
                entity.Property(e => e.IsDeleted).HasColumnName("is_deleted");
                entity.Property(e => e.LastChangeTime)
                    .HasDefaultValueSql("CURRENT_TIMESTAMP")
                    .HasColumnName("last_change_time");
                entity.Property(e => e.Title).HasColumnName("title");

                entity.HasOne(d => d.Category).WithMany(p => p.Notes).HasForeignKey(d => d.CategoryId);
            });

            modelBuilder.Entity<Setting>(entity =>
            {
                entity.ToTable("setting");

                entity.Property(e => e.Id)
                    .HasDefaultValue(1)
                    .HasColumnName("id");
                entity.Property(e => e.ColorTheme)
                    .HasDefaultValue(0)
                    .HasColumnName("color_theme");
                entity.Property(e => e.LocaldbName).HasColumnName("localdb_name");
                entity.Property(e => e.Token).HasColumnName("token");
            });

            OnModelCreatingPartial(modelBuilder);
        }

        partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
    }
}
