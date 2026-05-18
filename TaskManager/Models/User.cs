using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TaskManager.Models
{
    /// <summary>
    /// Пользователь системы
    /// </summary>
    [Table("Пользователь")]
    public class User
    {
        [Key]
        [Column("Код")]
        public int Id { get; set; }

        [Column("РольПользователя")]
        [StringLength(20)]
        [Required]
        public string RoleName { get; set; } = string.Empty;

        [Column("Имя")]
        [StringLength(50)]
        [Required]
        public string Name { get; set; } = string.Empty;

        [Column("Email")]
        [StringLength(50)]
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Column("ПарольHash")]
        [StringLength(255)]
        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        [Column("CreatedAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Column("IsDeleted")]
        public bool IsDeleted { get; set; } = false;

        // Навигационные свойства
        [ForeignKey("RoleName")]
        public virtual Role? Role { get; set; }

        public virtual ICollection<TaskItem> AssignedTasks { get; set; } = new List<TaskItem>();
        public virtual ICollection<Comment> Comments { get; set; } = new List<Comment>();
        public virtual ICollection<Project> ManagedProjects { get; set; } = new List<Project>();
    }
}
