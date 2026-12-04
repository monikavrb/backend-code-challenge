namespace ShipManagement.Infrastructure.Data;

/// <summary>
/// The stored procedures the API calls, all in the api schema. They are defined in
/// database/03_procedures.
/// </summary>
internal static class StoredProcedures
{
    public static class AccountTransaction
    {
        public const string Create = "api.AccountTransaction_Create";
        public const string GetById = "api.AccountTransaction_GetById";
        public const string List = "api.AccountTransaction_List";
        public const string Update = "api.AccountTransaction_Update";
        public const string Delete = "api.AccountTransaction_Delete";
    }

    public static class Budget
    {
        public const string Set = "api.Budget_Set";
        public const string Get = "api.Budget_Get";
        public const string List = "api.Budget_List";
        public const string Delete = "api.Budget_Delete";
    }

    public static class Crew
    {
        public const string ListByShip = "api.Crew_ListByShip";
    }

    public static class FinancialReport
    {
        public const string GetDetail = "api.FinancialReport_GetDetail";
        public const string GetSummary = "api.FinancialReport_GetSummary";
    }

    public static class Role
    {
        public const string List = "api.Role_List";
    }

    public static class Ship
    {
        public const string Create = "api.Ship_Create";
        public const string GetByCode = "api.Ship_GetByCode";
        public const string List = "api.Ship_List";
    }

    public static class User
    {
        public const string Create = "api.User_Create";
        public const string GetById = "api.User_GetById";
        public const string List = "api.User_List";
    }

    public static class UserShip
    {
        public const string Assign = "api.UserShip_Assign";
        public const string Unassign = "api.UserShip_Unassign";
        public const string ListByUser = "api.UserShip_ListByUser";
    }

    /// <summary>
    /// Parameters the code adds or reads by name. The others are passed as anonymous objects,
    /// whose property names are the parameter names.
    /// </summary>
    public static class Parameters
    {
        /// <summary>Output: true when the call created the row, false when it already existed.</summary>
        public const string Created = "Created";

        public const string PageNumber = "PageNumber";

        public const string PageSize = "PageSize";

        /// <summary>Output: the number of matching rows across every page.</summary>
        public const string TotalCount = "TotalCount";
    }
}
