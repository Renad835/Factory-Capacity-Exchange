using System.ComponentModel.DataAnnotations;

namespace factorycapacityexchange.DTOs
{
    public class UpdateMachineTypeCategoryDto
    {
        [Range(1, int.MaxValue)]
        public int CategoryId { get; set; }
    }
}
