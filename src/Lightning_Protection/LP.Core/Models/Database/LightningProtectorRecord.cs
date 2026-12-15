using System;

namespace LP.Core.Models.Database
{
    public class LightningProtectorRecord
    {
        public Guid Id { get; set; }
        public string Title { get; set; }
        public string Type { get; set; }
        public double HeightM { get; set; }
        public string Description { get; set; }
        public DateTime CreatedAt { get; set; }

        public LightningProtectorRecord(Guid id, string title, string type, double heightM, string description, DateTime createdAt)
        {
            Id = id;
            Title = title;
            Type = type;
            HeightM = heightM;
            Description = description;
            CreatedAt = createdAt;
        }
    }
}
