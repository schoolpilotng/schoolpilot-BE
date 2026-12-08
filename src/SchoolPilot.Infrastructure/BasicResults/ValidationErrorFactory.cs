
using SchoolPilot.Infrastructure.Validators;

namespace SchoolPilot.Infrastructure.BasicResults
{
    public interface IValidationErrorFactory
    {
        IValidationError Create(string propertyName, string message);
    }

    public class ValidationErrorFactory : IValidationErrorFactory
    {
        public IValidationError Create(string propertyName, string message)
        {
            return new ValidationError(propertyName, message);
        }
    }
}

