using CoffeeShop.Admin.Utilities;

namespace CoffeeShop.Admin.Tests;

/// <summary>Ảnh chụp form để hỏi "Bỏ dữ liệu đang nhập?" trước khi đóng hộp (D3, M6).</summary>
public class FormSnapshotTests
{
    private sealed class Form
    {
        public string? Ten { get; set; }
        public decimal? Gia { get; set; }
        public List<int> Mon { get; set; } = [];
    }

    [Fact]
    public void ChuaChup_KhongBaoDoi() => Assert.False(FormSnapshot.Changed(null, new Form { Ten = "a" }));

    [Fact]
    public void KhongDoi_KhongBaoDoi()
    {
        var form = new Form { Ten = "Cà phê", Gia = 29000, Mon = [1, 2] };
        Assert.False(FormSnapshot.Changed(FormSnapshot.Of(form), form));
    }

    [Fact]
    public void DoiTruong_BaoDoi()
    {
        var form = new Form { Ten = "Cà phê" };
        string? chup = FormSnapshot.Of(form);
        form.Gia = 1;
        Assert.True(FormSnapshot.Changed(chup, form));
    }

    [Fact]
    public void DoiDanhSachLongNhau_BaoDoi()
    {
        var form = new Form { Mon = [1] };
        string? chup = FormSnapshot.Of(form);
        form.Mon.Add(2);
        Assert.True(FormSnapshot.Changed(chup, form));
    }

    private sealed class FormTap
    {
        public HashSet<int> MaTenMons { get; set; } = [];
    }

    [Fact]
    public void BoTichRoiTichLai_TapMa_KhongBaoDoi()
    {
        var form = new FormTap { MaTenMons = [3, 1, 2] };
        string? chup = FormSnapshot.Of(form);
        form.MaTenMons.Remove(1);
        form.MaTenMons.Remove(2);
        form.MaTenMons.Add(2);
        form.MaTenMons.Add(1);
        Assert.False(FormSnapshot.Changed(chup, form));
        form.MaTenMons.Add(4);
        Assert.True(FormSnapshot.Changed(chup, form));
    }

    [Fact]
    public void GoRoiXoaHet_ChuoiRongNhuNull_KhongBaoDoi()
    {
        var form = new Form();
        string? chup = FormSnapshot.Of(form);
        form.Ten = "";
        Assert.False(FormSnapshot.Changed(chup, form));
    }
}
