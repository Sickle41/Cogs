using System.ComponentModel.DataAnnotations;

namespace WarmachineAPI.Models;

public class Campaign : IEntity, IAuditable
{
    public Guid Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
