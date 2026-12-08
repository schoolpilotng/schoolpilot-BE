

using SchoolPilot.Common.Extensions;
using System.ComponentModel.DataAnnotations;
using JetBrains.Annotations;

namespace SchoolPilot.Common.Attributes
{
    public class StringRangeAttribute : ValidationAttribute
    {
        [NotNull]
        private readonly HashSet<string> _allowableValues;

        public StringRangeAttribute(string[] allowableValues)
        {
            if (allowableValues.IsNullOrEmpty())
            {
                throw new ArgumentException("allowableValues cannot be null or empty.", nameof(allowableValues));
            }
            _allowableValues = new HashSet<string>(allowableValues, StringComparer.InvariantCultureIgnoreCase);
        }

        protected override ValidationResult IsValid(object value, ValidationContext validationContext)
        {
            switch (value)
            {
                case null:
                case string target when _allowableValues.Contains(target):
                case string[] arrayTarget when arrayTarget.All(a => _allowableValues.Contains(a)):
                    return ValidationResult.Success;
                default:
                    {
                        var msg = $"Please enter one of the allowable values: {string.Join(", ", _allowableValues)}.";
                        return new ValidationResult(msg);
                    }
            }
        }
    }
}
