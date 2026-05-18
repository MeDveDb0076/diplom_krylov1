using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TaskManager.Models
{
    /// <summary>
    /// Аудит изменений (логирование действий)
    /// </summary>
    [Table("Аудит")]
    public class AuditLog
    {
        [Key]
        [Column("Код")]
        public int Id { get; set; }

        [Column("КодЗадачи")]
        [Display(Name = "Задача")]
        public int? TaskId { get; set; }

        [Column("КодПользователя")]
        [Required]
        [Display(Name = "Пользователь")]
        public int UserId { get; set; }

        [Column("Действие")]
        [StringLength(50)]
        [Required]
        [Display(Name = "Действие")]
        public string Action { get; set; } = string.Empty;

        [Column("СтароеЗначение")]
        [Display(Name = "Старое значение")]
        public string? OldValue { get; set; }

        [Column("НовоеЗначение")]
        [Display(Name = "Новое значение")]
        public string? NewValue { get; set; }

        [Column("ДатаСоздания")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Навигационные свойства
        [ForeignKey("TaskId")]
        public virtual TaskItem? Task { get; set; }

        [ForeignKey("UserId")]
        public virtual User? User { get; set; }
    }
}
