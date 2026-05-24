namespace CatMergeRowPaw.Model.Observability
{
    public interface IModelObserver
    {
        void OnModelChanged(object sender, ModelChangeKind changeKind);
    }
}
