

using Microsoft.EntityFrameworkCore;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Entities.Schools;
using SchoolPilot.Data.Extensions;
using SchoolPilot.Data.Interfaces;

namespace SchoolPilot.Data.Entities.Students
{
    public class StudentClassHistory : ModeledEntity, IEntity, IAuditable, IAccountScope
    {
        public Guid Id { get; set; }

        public Guid AccountId { get; set; }

        public Guid StudentId { get; set; }

        public Guid ClassRoomId { get; set; }

        /// <summary>
        /// The session when the student entered this class.
        /// </summary>
        public SchoolSessions? Session { get; set; }

        /// <summary>
        /// The term when the student entered this class. Usually FirstTerm.
        /// </summary>
        public SchoolTerms? Term { get; set; }

        /// <summary>
        /// The effective date the student entered this class.
        /// </summary>
        public DateTime EffectiveFrom { get; set; }

        /// <summary>
        /// The date the student left this class.
        /// NULL = still in this class (the "open" membership).
        /// </summary>
        public DateTime? EffectiveTo { get; set; }

        /// <summary>
        /// What happened when the student left (Promoted, Graduated, Transferred, etc.).
        /// Null while still in the class.
        /// </summary>
        public StudentClassExitReason? ExitReason { get; set; }

        /// <summary>
        /// Free-text note — useful for "promoted from P2 to P3" audit messages.
        /// </summary>
        public string? Notes { get; set; }

        public DateTime? CreatedOn { get; set; }
        public DateTime? ModifiedOn { get; set; }

        // Navigation
        public virtual Student Student { get; set; }
        public virtual ClassRoom ClassRoom { get; set; }

        internal override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<StudentClassHistory>()
                .AddIndex(b => b.HasIndex(x => x.AccountId))
                .AddIndex(b => b.HasIndex(x => x.StudentId))
                .AddIndex(b => b.HasIndex(x => x.ClassRoomId))
                // Composite index for the most common historical lookup:
                // "which students were in class X during session Y, term Z?"
                .AddIndex(b => b.HasIndex(x => new { x.AccountId, x.ClassRoomId, x.Session, x.Term }))
                // Composite for "what classes has student X been in?"
                .AddIndex(b => b.HasIndex(x => new { x.AccountId, x.StudentId, x.Session, x.Term }));
        }
    }

    public enum StudentClassExitReason
    {
        Promoted = 1,
        Graduated = 2,
        Transferred = 3,
        Withdrawn = 4,
        Repeated = 5,
        ContinuedInSameClass = 6,
    }
}
