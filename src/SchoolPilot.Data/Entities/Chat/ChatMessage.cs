using Microsoft.EntityFrameworkCore;
using SchoolPilot.Data.Extensions;
using SchoolPilot.Data.Interfaces;
using System.ComponentModel.DataAnnotations;

namespace SchoolPilot.Data.Entities.Chat
{
    public class ChatMessage : ModeledEntity, IEntity, IAccountScope, IAuditable
    {
        public Guid Id { get; set; }
        public Guid AccountId { get; set; }
        public Guid ChatRoomId { get; set; }
        public Guid SenderUserId { get; set; }

        [MaxLength(4000)]
        public string Body { get; set; } = "";

        public ChatMessageType Type { get; set; } = ChatMessageType.Text;

        public Guid? AttachmentAssetId { get; set; }

        public Guid? ReplyToMessageId { get; set; }

        public bool IsEdited { get; set; }
        public bool IsDeleted { get; set; }
        public Guid? DeletedByUserId { get; set; }
        public DateTime? DeletedOn { get; set; }

        public DateTime? CreatedOn { get; set; }
        public DateTime? ModifiedOn { get; set; }
        public bool IsDeprecated { get; set; }

        public virtual ChatRoom ChatRoom { get; set; }

        internal override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ChatMessage>()
                .AddIndex(b => b.HasIndex(x => x.AccountId))
                .AddIndex(b => b.HasIndex(x => new { x.ChatRoomId, x.CreatedOn }))
                .AddIndex(b => b.HasIndex(x => x.SenderUserId));

            modelBuilder.Entity<ChatMessage>()
                .HasOne(m => m.ChatRoom)
                .WithMany(r => r.Messages)
                .HasForeignKey(m => m.ChatRoomId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }

    public enum ChatMessageType
    {
        Text = 1,
        Image = 2,   // reserved
        File = 3,    // reserved
        System = 4,  // reserved
    }
}