using Microsoft.EntityFrameworkCore;
using SchoolPilot.Data.Extensions;
using SchoolPilot.Data.Interfaces;

namespace SchoolPilot.Data.Entities.Chat
{
    public class ChatMember : ModeledEntity, IEntity, IAccountScope, IAuditable
    {
        public Guid Id { get; set; }
        public Guid AccountId { get; set; }
        public Guid ChatRoomId { get; set; }
        public Guid UserId { get; set; }

        /// <summary>Last time this user opened the room. Drives unread counts.</summary>
        public DateTime? LastReadOn { get; set; }

        public bool IsMuted { get; set; }
        public DateTime? JoinedOn { get; set; }
        public DateTime? LeftOn { get; set; }   // null = still in the room
        public bool IsDeprecated { get; set; }

        public DateTime? CreatedOn { get; set; }
        public DateTime? ModifiedOn { get; set; }

        public virtual ChatRoom ChatRoom { get; set; }

        internal override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ChatMember>()
                .AddIndex(builder => builder
                    .HasIndex(x => x.AccountId)
                )
                .AddIndex(builder => builder
                    .HasIndex(x => new { x.AccountId, x.UserId })
                )
                .AddIndex(builder => builder
                    .HasIndex(x => new { x.ChatRoomId, x.UserId })
                    .IsUnique()
                );

            modelBuilder.Entity<ChatMember>()
                .HasOne(m => m.ChatRoom)
                .WithMany(r => r.Members)
                .HasForeignKey(m => m.ChatRoomId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}