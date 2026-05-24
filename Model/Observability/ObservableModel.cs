namespace CatMergeRowPaw.Model.Observability
{
    public abstract class ObservableModel
    {
        private readonly List<IModelObserver> _observers = new();

        public void Subscribe(IModelObserver observer)
        {
            if (!_observers.Contains(observer))
            {
                _observers.Add(observer);
            }
        }

        public void Unsubscribe(IModelObserver observer) => _observers.Remove(observer);

        protected void Notify(ModelChangeKind changeKind = ModelChangeKind.All)
        {
            var snapshot = _observers.ToArray();
            foreach (var observer in snapshot)
            {
                observer.OnModelChanged(this, changeKind);
            }
        }
    }
}
