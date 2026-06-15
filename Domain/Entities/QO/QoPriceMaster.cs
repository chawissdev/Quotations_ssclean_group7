using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities.DB
{
    public class QoPriceMaster: EntityBase
    {
        public Guid PlId { get; set; }
        public string OuCode { get; set; }
        public string PlCode { get; set; }
        public string? PlType { get; set; }
        public string? PlNameTha { get; set; }
        public string? PlNameEng { get; set; }
        public string? CurrCode { get; set; }
        public string? Remark { get; set; }
        public string? VatType { get; set; }
    }

}
