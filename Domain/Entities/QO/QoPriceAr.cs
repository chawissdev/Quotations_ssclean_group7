namespace Domain.Entities.QO
{
    public class QoPriceAr : EntityBase
    {
        public long PlArId { get; set; }
        public long PlId { get; set; }
        public string? ArCode { get; set; }
        public string? RevisionFlag { get; set; }   // N=คงเดิม, A=เพิ่ม, D=ยกเลิก
        public string? OuCode { get; set; }
    }
}
