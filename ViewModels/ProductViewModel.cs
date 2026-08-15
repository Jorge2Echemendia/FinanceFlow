using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinanceFlow.Application.DTOs;
using FinanceFlow.Application.Interfaces;

namespace FinanceFlow.Presentation.ViewModels;

public partial class ProductViewModel : ViewModelBase
{
    private readonly IProductService _productService;

    [ObservableProperty]
    private string _newName = "";

    [ObservableProperty]
    private string _newDescription = "";

    [ObservableProperty]
    private decimal _newUnitPrice;

    [ObservableProperty]
    private decimal _newCostPrice;

    [ObservableProperty]
    private decimal _newStock;

    [ObservableProperty]
    private string _newCategory = "";

    [ObservableProperty]
    private bool _isEditing;

    [ObservableProperty]
    private Guid _editingId;

    public ObservableCollection<ProductDto> Products { get; } = [];

    public ProductViewModel(IProductService productService)
    {
        _productService = productService;
    }

    [RelayCommand]
    private async Task LoadProductsAsync() => await ExecuteSafe(async () =>
    {
        var products = await _productService.GetAllAsync();
        Products.Clear();
        foreach (var p in products)
            Products.Add(p);
    });

    [RelayCommand]
    private async Task CreateProductAsync() => await ExecuteSafe(async () =>
    {
        if (string.IsNullOrWhiteSpace(NewName))
        {
            ErrorMessage = "El nombre del producto es obligatorio.";
            HasError = true;
            return;
        }

        var dto = new CreateProductDto(NewName, NewDescription, NewUnitPrice, NewCostPrice, NewStock, NewCategory);
        await _productService.CreateAsync(dto);
        await LoadProductsAsync();
        ClearForm();
    });

    [RelayCommand]
    private void EditProduct(ProductDto product)
    {
        IsEditing = true;
        EditingId = product.Id;
        NewName = product.Name;
        NewDescription = product.Description;
        NewUnitPrice = product.UnitPrice;
        NewCostPrice = product.CostPrice;
        NewStock = product.Stock;
        NewCategory = product.Category;
        ClearError();
    }

    [RelayCommand]
    private async Task UpdateProductAsync() => await ExecuteSafe(async () =>
    {
        if (string.IsNullOrWhiteSpace(NewName))
        {
            ErrorMessage = "El nombre del producto es obligatorio.";
            HasError = true;
            return;
        }

        var dto = new UpdateProductDto(NewName, NewDescription, NewUnitPrice, NewCostPrice, NewStock, NewCategory);
        await _productService.UpdateAsync(EditingId, dto);
        await LoadProductsAsync();
        ClearForm();
    });

    [RelayCommand]
    private async Task DeleteProductAsync(Guid id) => await ExecuteSafe(async () =>
    {
        await _productService.DeleteAsync(id);
        await LoadProductsAsync();
    });

    [RelayCommand]
    private void CancelEdit()
    {
        ClearForm();
        ClearError();
    }

    private void ClearForm()
    {
        NewName = "";
        NewDescription = "";
        NewUnitPrice = 0;
        NewCostPrice = 0;
        NewStock = 0;
        NewCategory = "";
        IsEditing = false;
        EditingId = Guid.Empty;
    }
}
