namespace XHS.Model
{
    public class CustomerInfo
    {
        public int? Id { get; set; }

        public string CustomerAbbr { get; set; }

        public string CustomerName { get; set; }

        public string CustomerGroup { get; set; }

        public string ConfigPath { get; set; }

        public string ConfigFileName { get; set; }

        public bool Enabled { get; set; }

        public string Remark { get; set; }
    }
}
