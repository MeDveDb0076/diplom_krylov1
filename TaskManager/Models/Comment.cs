using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TaskManager.Models
{
    /// <summary>
    /// Комментарий к задаче
    /// </summary>
    [Table("Комментарий")]
    public class Comment
    {
        [Key]
        [Column("Код")]
        public int Id { get; set; }

        [Column("КодЗадачи")]
        [Required(ErrorMessage = "Задача обязательна")]
        [Display(Name = "Задача")]
        public int TaskId { get; set; }

        [Column("КодПользователя")]
        [Required(ErrorMessage = "Автор обязателен")]
        [Display(Name = "Автор")]
        public int UserId { get; set; }

        [Column("Текст")]
        [Required(ErrorMessage = "Текст комментария обязателен")]
        [StringLength(int.MaxValue)]
        [Display(Name = "Текст")]
        public string Text { get; set; } = string.Empty;

        [Column("ДатаСоздания")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Column("IsDeleted")]
        public bool IsDeleted { get; set; } = false;

        // Навигационные свойства
        [ForeignKey("TaskId")]
        public virtual TaskItem? Task { get; set; }

        [ForeignKey("UserId")]
        public virtual User? User { get; set; }
    }
}
