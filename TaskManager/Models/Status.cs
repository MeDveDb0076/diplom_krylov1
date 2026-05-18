using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TaskManager.Models
{
    /// <summary>
    /// Справочник статусов задач
    /// </summary>
    [Table("Статус")]
    public class Status
    {
        [Key]
        [Column("Наименование")]
        [StringLength(20)]
        [Required]
        public string Name { get; set; } = string.Empty;

        // Навигационное свойство
        public virtual ICollection<TaskItem> Tasks { get; set; } = new List<TaskItem>();
    }
}
