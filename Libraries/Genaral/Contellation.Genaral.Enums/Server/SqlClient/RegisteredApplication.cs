namespace Contellation.Genaral.Enums.Server
{
    [CLSCompliant(false)]
    public enum RegisteredApplication : ushort
    {
        Unknown = 0,
        EntityFrameworkCore = 1,
        SemanticKernel = 2,
        ManagementStudio = 3,
        SqlManagementObjects = 4,
        DataTierApplicationFramework = 5,
        SqlToolsService = 6,
        AspNetCoreDistributedSqlServerCache = 7,
        EntityFramework = 8,
        AzureFunctionsSqlExtension = 9,
        OrleansAdoNet = 10,
        DurableTaskSqlServer = 11,
        SqlPackage = 12,
        DataApiBuilder = 13
    }
}
