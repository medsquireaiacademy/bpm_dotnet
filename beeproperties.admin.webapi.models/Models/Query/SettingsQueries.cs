namespace beeproperties.admin.webapi.models.Models.Query
{
    public class GetAllServiceCategoriesQuery
    {
        public string? Status { get; set; }
        public string? SearchTerm { get; set; }
    }

    public class GetIssueCategoriesQuery
    {
        public string? Status { get; set; }
        public string? SearchTerm { get; set; }
    }

    public class GetIssueSubCategoriesQuery
    {
        public int? IssueCategoryId { get; set; }
        public string? CategoryName { get; set; }
        public string? Status { get; set; }
    }

    public class GetMasterLookupsQuery
    {
        public string? LookupGroup { get; set; }
    }

    public class GetAppPreferencesQuery
    {
    }
}
