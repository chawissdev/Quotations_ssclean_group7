using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities.IV
{
    public class IvServiceItem: EntityBase
    {
        public int ItemId { get; set; }  // serial4 => int
        public string OuCode { get; set; }
        public string ItemCode { get; set; }
        public string? ItemName { get; set; }
        public string? ItemNameEng { get; set; }
        public string? ProductType { get; set; }
        public bool Active { get; set; }   // DB: boolean (ตาม requirement)
    }

}
