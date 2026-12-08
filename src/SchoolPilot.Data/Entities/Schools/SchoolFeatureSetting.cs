

using Microsoft.EntityFrameworkCore;
using SchoolPilot.Data.Extensions;
using SchoolPilot.Data.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Globalization;

namespace SchoolPilot.Data.Entities.Schools
{
    public class SchoolFeatureSetting : ModeledEntity, IEntity, IAccountScope, IAuditable
    {
        public Guid Id { get; set; }

        public Guid AccountId { get; set; }

        public Guid SchoolId { get; set; }

        public Guid? LocationId { get; set; }

        public FeatureCategory Category { get; set; }

        public Feature Feature { get; set; }

        [MaxLength(100)]
        public string ValueType { get; private set; }

        public int Value { get; private set; }

        public bool CheckFeature<TEnum>(TEnum value) where TEnum : struct, IComparable, IFormattable, IConvertible
        {
            return ((TEnum)GetValue()).Equals(value);
        }

        public object GetValue()
        {
            var enumType = Type.GetType(ValueType);
            Debug.Assert(enumType != null, nameof(enumType) + " != null");
            return Enum.ToObject(enumType, Value);
        }

        public void SetValue<TEnum>(TEnum value) where TEnum : struct, IComparable, IFormattable, IConvertible
        {
            Value = value.ToInt32(new NumberFormatInfo());
            ValueType = typeof(TEnum).FullName;
        }

        public DateTime? CreatedOn { get; set; }

        public DateTime? ModifiedOn { get; set; }

        public Guid? ModifiedBy { get; set; }

        internal override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<SchoolFeatureSetting>()
                .AddIndex(builder => builder
                    .HasIndex(featureSetting => featureSetting.AccountId)
                    .HasDatabaseName("IDX_SchoolFeatureSetting_AccountId")
                )
                .AddIndex(builder => builder
                    .HasIndex(featureSetting => new
                    {
                        featureSetting.SchoolId,
                        featureSetting.Category
                    })
                    .HasDatabaseName("IDX_SchoolFeatureSetting_PId_Category"))
                .AddIndex(builder => builder.HasIndex(featureSetting => featureSetting.LocationId));
        }
    }

    public enum FeatureCategory
    {
        Notifications = 1
    }

    public enum Feature
    {
        
    }

    public enum FeatureToggle
    {
        Disabled,
        Enabled
    }
}
