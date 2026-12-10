using CoffeeShop.Admin.Models;
using CoffeeShop.Admin.Utilities;

namespace CoffeeShop.Admin.Tests;

/// <summary>Luật kiểm tra công thức (Module 2 — Q1, P1, việc 2.4) và nhãn "Chưa có công thức".</summary>
public class RecipeRulesTests
{
    private static readonly List<NguyenLieu> Ingredients =
    [
        new() { MaNguyenLieu = 1, TenNguyenLieu = "Cà phê hạt", DonViTinh = "gram", DangSuDung = true },
        new() { MaNguyenLieu = 2, TenNguyenLieu = "Sữa đặc", DonViTinh = "ml", DangSuDung = true },
        new() { MaNguyenLieu = 3, TenNguyenLieu = "Trân châu", DonViTinh = "gram", DangSuDung = false },
        new() { MaNguyenLieu = 4, TenNguyenLieu = "Bánh Tiramisu", DonViTinh = "cái", DangSuDung = true, LoaiHang = LoaiHangKho.BanSan },
    ];

    private static RecipeRow Row(int id, decimal? amount) => new() { MaNguyenLieu = id, LuongSuDung = amount };

    [Fact]
    public void Validate_ValidRecipe_ReturnsNull()
    {
        Assert.Null(RecipeRules.Validate([Row(1, 20), Row(2, 30)], Ingredients, required: true));
    }

    [Fact]
    public void Validate_FractionalAmount_IsRejected()
    {
        Assert.Equal("Định lượng nhập số nguyên (gam, ml, cái…).",
            RecipeRules.Validate([Row(1, 20), Row(2, 30.5m)], Ingredients, required: true));
    }

    [Fact]
    public void Validate_EmptyRecipe_RequiredForDish_NotForTopping()
    {
        Assert.Equal("Thêm ít nhất một nguyên liệu.", RecipeRules.Validate([], Ingredients, required: true));
        Assert.Null(RecipeRules.Validate([], Ingredients, required: false));
    }

    [Fact]
    public void Validate_RowWithoutIngredient_IsRejected()
    {
        Assert.Equal("Chọn nguyên liệu cho mọi dòng (hoặc xóa dòng trống).",
            RecipeRules.Validate([Row(1, 20), Row(0, 5)], Ingredients, required: true));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    public void Validate_AmountNotPositive_IsRejected(double? amount)
    {
        Assert.Equal("Định lượng phải lớn hơn 0.",
            RecipeRules.Validate([Row(1, (decimal?)amount)], Ingredients, required: true));
    }

    [Fact]
    public void Validate_AmountAtLimits()
    {
        Assert.Null(RecipeRules.Validate([Row(1, 1)], Ingredients, required: true));
        Assert.Equal("Định lượng nhập số nguyên (gam, ml, cái…).", RecipeRules.Validate([Row(1, 0.5m)], Ingredients, required: true));
        Assert.Null(RecipeRules.Validate([Row(1, RecipeRules.MaxAmount)], Ingredients, required: true));
        Assert.Equal("Định lượng quá lớn.",
            RecipeRules.Validate([Row(1, RecipeRules.MaxAmount + 1)], Ingredients, required: true));
    }

    [Fact]
    public void Validate_DuplicateIngredient_IsRejected()
    {
        Assert.Equal("Mỗi nguyên liệu chỉ xuất hiện một lần.",
            RecipeRules.Validate([Row(1, 20), Row(1, 10)], Ingredients, required: true));
    }

    [Fact]
    public void Validate_StoppedIngredient_IsRejectedByName()
    {
        string? error = RecipeRules.Validate([Row(1, 20), Row(3, 30)], Ingredients, required: false);

        Assert.Equal("Nguyên liệu đã ngừng sử dụng: Trân châu — thay bằng nguyên liệu đang dùng.", error);
    }

    [Fact]
    public void Validate_BanhInDrinkRecipe_IsRejectedByName()
    {
        string? error = RecipeRules.Validate([Row(1, 20), Row(4, 1)], Ingredients, required: true, LoaiHangKho.PhaChe);

        Assert.Equal("Hàng bán sẵn không dùng làm nguyên liệu pha chế: Bánh Tiramisu.", error);
    }

    [Fact]
    public void IsWrongKind_ComparesWithExpectedKind()
    {
        Assert.True(RecipeRules.IsWrongKind(Row(4, 1), Ingredients, LoaiHangKho.PhaChe));
        Assert.False(RecipeRules.IsWrongKind(Row(1, 1), Ingredients, LoaiHangKho.PhaChe));
        Assert.False(RecipeRules.IsWrongKind(Row(0, 1), Ingredients, LoaiHangKho.PhaChe));   // dòng chưa chọn
    }

    [Fact]
    public void IsStopped_OnlyForStoppedIngredient()
    {
        Assert.True(RecipeRules.IsStopped(Row(3, 1), Ingredients));
        Assert.False(RecipeRules.IsStopped(Row(1, 1), Ingredients));
        Assert.False(RecipeRules.IsStopped(Row(0, 1), Ingredients));   // dòng chưa chọn
        Assert.False(RecipeRules.IsStopped(Row(99, 1), Ingredients));  // nguyên liệu không có trong danh sách
    }

    [Fact]
    public void ToRequest_And_FromLines_KeepIngredientAndAmount()
    {
        var request = RecipeRules.ToRequest([Row(1, 20), Row(2, 30.5m)]);

        Assert.Collection(request,
            r => { Assert.Equal(1, r.MaNguyenLieu); Assert.Equal(20m, r.LuongSuDung); },
            r => { Assert.Equal(2, r.MaNguyenLieu); Assert.Equal(30.5m, r.LuongSuDung); });

        var rows = RecipeRules.FromLines([new CongThucDong { MaCongThuc = 7, MaNguyenLieu = 2, TenNguyenLieu = "Sữa đặc", LuongSuDung = 12 }]);

        var row = Assert.Single(rows);
        Assert.Equal(2, row.MaNguyenLieu);
        Assert.Equal(12m, row.LuongSuDung);
    }
}
