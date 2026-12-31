using Cladophlebis.Utils;
using R3;
using System.Reflection;

namespace Suito.ViewModels
{
    public class AboutWindowViewModel : ViewModelBase
    {
        public BindableReactiveProperty<string> AppTitle { get; }

        public BindableReactiveProperty<string> AppVersion { get; }

        public BindableReactiveProperty<string> AppCopyright { get; }

        public BindableReactiveProperty<string> AppDescription { get; }

        public AboutWindowViewModel()
        {
            AppTitle = new BindableReactiveProperty<string>().AddTo(ref disposables);
            AppVersion = new BindableReactiveProperty<string>().AddTo(ref disposables);
            AppCopyright = new BindableReactiveProperty<string>().AddTo(ref disposables);
            AppDescription = new BindableReactiveProperty<string>().AddTo(ref disposables);
            var asm = Assembly.GetExecutingAssembly();
            AppTitle.Value = asm.GetName().Name ?? "(AppTitle)";
            AppVersion.Value = asm.GetName().Version?.ToString(3) ?? "(AppVersion)";
            AppCopyright.Value = (Attribute.GetCustomAttribute(asm, typeof(AssemblyCopyrightAttribute)) as AssemblyCopyrightAttribute)?.Copyright ?? "(Copyright)";
            AppDescription.Value = (Attribute.GetCustomAttribute(asm, typeof(AssemblyDescriptionAttribute)) as AssemblyDescriptionAttribute)?.Description ?? "(Description)";
        }
    }
}
