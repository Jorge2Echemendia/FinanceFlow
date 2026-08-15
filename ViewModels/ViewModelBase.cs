using CommunityToolkit.Mvvm.ComponentModel;

namespace FinanceFlow.Presentation.ViewModels;

public abstract partial class ViewModelBase : ObservableObject
{
    private string _errorMessage = "";
    private bool _hasError;

    public string ErrorMessage
    {
        get => _errorMessage;
        set => SetProperty(ref _errorMessage, value);
    }

    public bool HasError
    {
        get => _hasError;
        set => SetProperty(ref _hasError, value);
    }

    protected void ClearError()
    {
        ErrorMessage = "";
        HasError = false;
    }

    protected async Task ExecuteSafe(Func<Task> action)
    {
        try
        {
            ClearError();
            await action();
        }
        catch (Exception ex)
        {
            SetError(ex);
        }
    }

    protected void SetError(Exception ex)
    {
        ErrorMessage = ex switch
        {
            KeyNotFoundException => ex.Message,
            ArgumentException argEx => argEx.Message,
            InvalidOperationException ioe => ioe.Message,
            _ => $"Error inesperado: {ex.Message}"
        };
        HasError = true;
    }
}
