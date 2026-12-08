using Microsoft.EntityFrameworkCore;
using SchoolPilot.Data.Extensions;
using SchoolPilot.Data.Interfaces;
using System.ComponentModel.DataAnnotations;

namespace SchoolPilot.Data.Entities.Chat
{
    public class ChatRoom : ModeledEntity, IEntity, IAccountScope, IAuditable
    {
        public Guid Id { get; set; }
        public Guid AccountId { get; set; }

        /// <summary>
        /// Null for direct rooms (UI derives from the other member).
        /// Set for future group rooms.
        /// </summary>
        [MaxLength(200)]
        public string? Name { get; set; }

        public ChatRoomType Type { get; set; }

        /// <summary>
        /// Deterministic key for direct rooms: two user GUIDs sorted and joined
        /// with a colon. Enforces "one room per pair" via a unique index.
        /// Null for group rooms.
        /// </summary>
        [MaxLength(100)]
        public string? DirectRoomKey { get; set; }

        /// <summary>Denormalized — the timestamp of the newest message in the room.</summary>
        public DateTime? LastMessageOn { get; set; }

        public DateTime? CreatedOn { get; set; }
        public DateTime? ModifiedOn { get; set; }
        public bool IsDeprecated { get; set; }

        public virtual ICollection<ChatMember> Members { get; set; } = new List<ChatMember>();
        public virtual ICollection<ChatMessage> Messages { get; set; } = new List<ChatMessage>();

        internal override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ChatRoom>()
                .AddIndex(builder => builder
                    .HasIndex(x => x.AccountId)
                )
                .AddIndex(builder => builder
                    .HasIndex(x => new { x.AccountId, x.LastMessageOn })
                )
                .AddIndex(builder => builder
                    .HasIndex(x => new { x.AccountId, x.DirectRoomKey })
                    .IsUnique()
                    .HasFilter("\"DirectRoomKey\" IS NOT NULL")
                );
        }
    }

    public enum ChatRoomType
    {
        Direct = 1,
        Group = 2,   // reserved — not enabled in MVP
    }
}