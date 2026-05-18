using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TaskManager.Models
{
    /// <summary>
    /// Проект
    /// </summary>
    [Table("Проект")]
    public class Project
    {
        [Key]
        [Column("Код")]
        public int Id { get; set; }

        [Column("Название")]
        [StringLength(50)]
        [Required(ErrorMessage = "Название проекта обязательно")]
        [Display(Name = "Название")]
        public string Title { get; set; } = string.Empty;

        [Column("Описание")]
        [StringLength(int.MaxValue)]
        [Display(Name = "Описание")]
        public string? Description { get; set; }

        [Column("КодМенеджера")]
        [Display(Name = "Менеджер")]
        public int? ManagerId { get; set; }

        [Column("CreatedAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Column("IsDeleted")]
        public bool IsDeleted { get; set; } = false;

        // Навигационные свойства
        [ForeignKey("ManagerId")]
        public virtual User? Manager { get; set; }

        public virtual ICollection<TaskItem> Tasks { get; set; } = new List<TaskItem>();
    }
}
