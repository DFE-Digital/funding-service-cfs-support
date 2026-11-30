namespace StoreExporter
{
    public class HierarchyItemRecord
    {
        public int ID { get; set; }
        public int ParentID { get; set; }
        public int Type { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
    }
    public class ProductRecord
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Script { get; set; }
        public string ProductType { get; set; }
        public int ScenarioId { get; set; }
        public string ScenarioName { get; set; }
        public string FolderName { get; set; }
        public int? DecimalPlaces { get; set; }
        public string FundingStreamId { get; set; }
        public string FundingStreamName { get; set; }
        public string AllocationLineId { get; set; }
        public string AllocationLineName { get; set; }
        public string PeriodId { get; set; }
        public string PeriodName { get; set; }
    }


}
