using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TaskManager.Models
{
    /// <summary>
    /// Справочник ролей пользователей
    /// </summary>
    [Table("Роль")]
    public class Role
    {
        [Key]
        [Column("Наименование")]
        [StringLength(20)]
        [Required]
        public string Name { get; set; } = string.Empty;

        // Навигационное свойство
        public virtual ICollection<User> Users { get; set; } = new List<User>();
    }
}
