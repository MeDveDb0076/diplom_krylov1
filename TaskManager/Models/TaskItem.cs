using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TaskManager.Models
{
    /// <summary>
    /// Задача проекта (центральная сущность)
    /// </summary>
    [Table("Задача")]
    public class TaskItem
    {
        [Key]
        [Column("Код")]
        public int Id { get; set; }

        [Column("КодПроекта")]
        [Required(ErrorMessage = "Проект обязателен")]
        [Display(Name = "Проект")]
        public int ProjectId { get; set; }

        [Column("КодИсполнителя")]
        [Display(Name = "Исполнитель")]
        public int? AssigneeId { get; set; }

        [Column("НаименованиеСтатуса")]
        [StringLength(20)]
        [Required(ErrorMessage = "Статус обязателен")]
        [Display(Name = "Статус")]
        public string StatusName { get; set; } = "К выполнению";

        [Column("Название")]
        [StringLength(50)]
        [Required(ErrorMessage = "Название задачи обязательно")]
        [Display(Name = "Название")]
        public string Title { get; set; } = string.Empty;

        [Column("Описание")]
        [StringLength(int.MaxValue)]
        [Display(Name = "Описание")]
        public string? Description { get; set; }

        [Column("ДатаОкончания")]
        [DataType(DataType.Date)]
        [Display(Name = "Срок выполнения")]
        public DateTime? DueDate { get; set; }

        [Column("Приоритет")]
        [Range(1, 4, ErrorMessage = "Приоритет должен быть от 1 до 4")]
        [Required(ErrorMessage = "Приоритет обязателен")]
        [Display(Name = "Приоритет")]
        public int Priority { get; set; } = 2;

        [Column("CreatedAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Column("UpdatedAt")]
        public DateTime? UpdatedAt { get; set; }

        [Column("IsDeleted")]
        public bool IsDeleted { get; set; } = false;

        // Навигационные свойства
        [ForeignKey("ProjectId")]
        public virtual Project? Project { get; set; }

        [ForeignKey("AssigneeId")]
        public virtual User? Assignee { get; set; }

        [ForeignKey("StatusName")]
        public virtual Status? Status { get; set; }

        public virtual ICollection<Comment> Comments { get; set; } = new List<Comment>();

        // Метод для получения текстового представления приоритета
        public string GetPriorityText() => Priority switch
        {
            1 => "Низкий",
            2 => "Средний",
            3 => "Высокий",
            4 => "Критичный",
            _ => "Неизвестно"
        };

        // Метод для получения CSS-класса приоритета
        public string GetPriorityClass() => Priority switch
        {
            1 => "priority-low",
            2 => "priority-medium",
            3 => "priority-high",
            4 => "priority-critical",
            _ => ""
        };
    }
}
