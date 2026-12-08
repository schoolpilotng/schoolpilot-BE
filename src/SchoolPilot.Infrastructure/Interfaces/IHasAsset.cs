
using System.ComponentModel.DataAnnotations;

namespace SchoolPilot.Infrastructure.Interfaces
{
    public interface IHasAsset
    {
        string FileName { get; set; }
        byte[] FileData { get; set; }      
        string AssetToken { get; set; }     
        Guid AssetId { get; set; }
    }
}
