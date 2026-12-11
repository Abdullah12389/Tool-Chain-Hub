public interface IContributerRepository : IGenericRepository<Contributer>
{
    public Task<int> TransferOwnership(int workflowId, string ownerId, string contributerId);
}