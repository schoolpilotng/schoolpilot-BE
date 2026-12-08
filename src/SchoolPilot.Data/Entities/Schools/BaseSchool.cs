

using Microsoft.EntityFrameworkCore;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Extensions;
using SchoolPilot.Data.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SchoolPilot.Data.Entities.Schools
{
    public class BaseSchool : ModeledEntity, IEntity, IAuditable, IArchivable, IAccountScope
    {
        public Guid Id { get; set; }

        public Guid AccountId { get; set; }

        [StringLength(256)]
        [Required]
        public string SchoolName { get; set; }

        public string? SchoolEmail { get; set; }

        public string? ShortCode { get; set; }

        public string? PrincipalName { get; set; }

        [Range(1000, 9999)]
        public int? YearofEstablishment { get; set; }

        public SchoolTerms? CurrentTerm { get; set; }

        public DateTime? CurrentTermStartDate { get; set; }

        public DateTime? CurrentTermEndDate { get; set; }

        public DateTime? NextTermBegins { get; set; }

        public SchoolSessions? CurrentSessions { get; set; }

        public SchoolCategory SchoolCategory { get; set; }

        public StreamSelectionStart StreamSelectionStart { get; set; }

        public SchoolType SchoolType { get; set; }

        public SchoolStatus SchoolStatus { get; set; }

        public string? SchoolMotto {  get; set; }

        public Guid? ContactPersonId { get; set; }

        public Guid? SchoolPrimaryAdress_Id { get; set; }

        [ForeignKey(nameof(SchoolPrimaryAdress_Id))]
        public virtual Address? SchoolPrimaryAdress { get; set; }

        public bool IsDisabled { get; set; }

        public Guid? LogoAssetId {  get; set; }

        public DateTime? CreatedOn { get; set; }

        public DateTime? ModifiedOn { get; set; }

        public bool IsDeprecated { get; set; }

        internal override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<BaseSchool>()
                .AddIndex(builder => builder
                .HasIndex(inquiry => inquiry.AccountId));
        }
    }
}
