using R3;

namespace Suito.ViewModels
{
    public class ViewModelBase : IDisposable
    {
        protected DisposableBag disposables;

        public void Dispose() => disposables.Dispose();
    }
}
