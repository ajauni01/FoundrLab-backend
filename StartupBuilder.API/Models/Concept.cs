using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StartupBuilder.API.Models
{
    [Table("concepts")]
    public class Concept
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Required]
        [Column("user_id")]
        public int UserId { get; set; }

        [Required]
        [Column("name")]
        [MaxLength(500)]
        public string Name { get; set; } = string.Empty;

        [Column("description")]
        [MaxLength(2000)]
        public string? Description { get; set; }

        [Column("domain")]
        [MaxLength(200)]
        public string? Domain { get; set; }

        [Column("problem_statement")]
        [MaxLength(1000)]
        public string? ProblemStatement { get; set; }

        [Column("problem_id")]
        public int? ProblemId { get; set; }

        [Column("market_analysis")]
        public string? MarketAnalysis { get; set; }

        [Required]
        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Required]
        [Column("updated_at")]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        [ForeignKey("UserId")]
        public virtual ApplicationUser User { get; set; } = null!;

        [ForeignKey("ProblemId")]
        public virtual Problem? Problem { get; set; }
    }
}