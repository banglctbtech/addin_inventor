# Kickstart Inventor Add-in (Inventor 2026)

**Repo:** [https://github.com/banglctbtech/addin_inventor](https://github.com/banglctbtech/addin_inventor)

```bash
git clone https://github.com/banglctbtech/addin_inventor.git
cd addin_inventor
```

Add-in C# (.NET 8, `net8.0-windows`, x64) cho Autodesk Inventor 2026 với tab ribbon **Kickstart** (nhãn giao diện tiếng Việt).

## Tính năng

1. **Thiết lập iProperties** — Part Number, Description, Title, Author, Project và thuộc tính tùy chỉnh; một tài liệu hoặc hàng loạt theo component của Assembly. Cấu hình bằng JSON (placeholder `{FILENAME}`, `{MATERIAL}`, `{DATE}`, `{USER}`, `{FILEPATH}`).
2. **Xuất BOM Excel** (ClosedXML) — Structured / Parts Only; thêm cột L×W×H (hộp bao), khối lượng chi tiết (kg), khối lượng phôi.
3. **Xuất DXF hàng loạt** — flat pattern sheet metal + bản vẽ `.idw` cạnh file chi tiết (nếu có); đặt tên theo Part Number; ghi log.
4. **Tạo bản vẽ tự động** — `.idw` từ Part/Assembly (template tùy chọn), base view + projected views, scale vừa khung, Parts List cho assembly.

### Công thức khối lượng phôi

1. Lấy hộp bao: ưu tiên `OrientedMinimumRangeBox` của thân đầu tiên, không có thì `RangeBox`. Cạnh quy về mm, sắp `L ≥ W ≥ H`.
2. Với lượng dư gia công `a` (mm, cấu hình trên hộp thoại):
   - `L' = L + 2a`, `W' = W + 2a`
   - `H' = H + 2a` nếu bật “cộng lượng dư lên chiều dày”; ngược lại `H' = H`
3. `m_phôi (kg) = (L' · W' · H') · ρ / 1e6` với `ρ` mật độ vật liệu (g/cm³) từ Material / MassProperties (có mật độ dự phòng).

## Cấu trúc thư mục

Repo standalone (root = solution): [banglctbtech/addin_inventor](https://github.com/banglctbtech/addin_inventor). Tách từ `kickstart/InventorAddin/`.

```
.
  InventorAddin.sln
  Directory.Build.props          # HintPath Interop + cờ UseInventorStub
  LICENSE                        # MIT
  README.md
  installer/
    KickstartInventor.iss        # Inno Setup → Setup.exe
    validate-iss.py              # kiểm tra tĩnh file .iss (Linux/CI)
  scripts/
    Build-Installer.ps1          # tạo dist/InventorAddin-Setup.exe
    Install-AddIn.ps1
    Uninstall-AddIn.ps1
  src/InventorAddin/             # dự án add-in (ship)
  stubs/InventorInterop.Stub/    # stub compile trên Linux/CI — KHÔNG deploy
```

## Yêu cầu

- Windows x64, Autodesk Inventor 2026
- .NET 8 SDK
- Visual Studio 2022 (khuyến nghị) hoặc `dotnet` CLI
- File Interop thật:  
  `C:\Program Files\Autodesk\Inventor 2026\Bin\Public Assemblies\Autodesk.Inventor.Interop.dll`

## Build

### Trên máy có Inventor (production)

```powershell
dotnet build InventorAddin.sln -c Release -p:Platform=x64 -p:UseInventorStub=false
```

### Compile-check không có Inventor (Linux/CI)

```bash
dotnet build InventorAddin.sln -c Release -p:Platform=x64 -p:UseInventorStub=true
python3 installer/validate-iss.py
```

Stub nằm riêng trong `stubs/` và **không được đóng gói** bởi `Install-AddIn.ps1` (script còn xóa `Autodesk.Inventor.Interop.dll` khỏi output nếu lẫn stub).

## Cài đặt

Chạy PowerShell **Run as Administrator** (ghi `%ProgramData%`):

```powershell
cd scripts
.\Install-AddIn.ps1 -Configuration Release -Mode Bundle
```

- **Bundle (mặc định):** `%ProgramData%\Autodesk\ApplicationPlugins\KickstartInventor.bundle\` + `PackageContents.xml`
- **AddinsFolder:** `%ProgramData%\Autodesk\Inventor 2026\Addins\`

Gỡ:

```powershell
.\Uninstall-AddIn.ps1
```

Khởi động lại Inventor → tab **Kickstart** → panel **Công cụ**.

Người dùng cuối nên nhận **một file** `InventorAddin-Setup.exe` (mục dưới), không cần SDK.

## Tạo file cài đặt và chia sẻ

File `InventorAddin-Setup.exe` cài vào `%ProgramData%\Autodesk\ApplicationPlugins\KickstartInventor.bundle`, tiếng Việt, có mục Gỡ cài đặt trong Apps & features, và xóa bundle khi uninstall. Nếu máy chưa có Inventor 2026, installer **cảnh báo** nhưng vẫn cho cài. Nếu chưa có .NET 8 Desktop Runtime (x64), installer hỏi có mở trang tải về không (bỏ qua khi publish `-SelfContained`).

### Máy build (Windows + Inventor 2026)

1. Cài [Inno Setup 6](https://jrsoftware.org/isinfo.php):

   ```powershell
   winget install JRSoftware.InnoSetup
   ```

2. Tạo installer:

   ```powershell
   cd scripts
   .\Build-Installer.ps1
   ```

   Mặc định: `win-x64`, `UseInventorStub=false`, **không** self-contained (nhẹ hơn; kiểm tra .NET 8 lúc cài).  
   Kèm runtime (file lớn hơn, máy khách không cần cài .NET riêng):

   ```powershell
   .\Build-Installer.ps1 -SelfContained
   ```

3. Kết quả: `dist\InventorAddin-Setup.exe`

Nếu thiếu Inno Setup hoặc `Autodesk.Inventor.Interop.dll`, script in rõ đường dẫn / lệnh `winget` rồi dừng — **không** đóng gói stub Interop.

### Đăng GitHub Releases (gửi link cho người dùng)

1. Đẩy tag phiên bản (ví dụ `v1.0.0`) và mở [GitHub Releases](https://docs.github.com/en/repositories/releasing-projects-on-github/managing-releases-in-a-repository) trên repo.
2. **Draft a new release** → chọn tag → tiêu đề ví dụ `Kickstart Inventor Tools 1.0.0`.
3. Đính kèm `InventorAddin-Setup.exe` (binary, không zip source).
4. Publish release → gửi người dùng **link tải asset** (không cần clone repo hay cài Visual Studio).

Người dùng: tải Setup.exe → Run as administrator → cài → mở lại Inventor 2026 → tab **Kickstart**. Gỡ: Settings → Apps, hoặc `Uninstall-AddIn.ps1` trên máy dev.

## Kiểm thử gợi ý (trên Windows + Inventor)

| Bước | Kỳ vọng |
|------|---------|
| Mở Part, chạy iProperties | Ghi đúng property / custom theo JSON |
| Mở Assembly, áp dụng hàng loạt | Unique document được cập nhật |
| Xuất BOM | File `.xlsx` có cột kích thước, mass, phôi + sheet công thức |
| Sheet metal + Xuất DXF | `*_Flat.dxf` + file log |
| Tạo bản vẽ từ Assembly | `.idw` có base/projected; Parts List nếu BOM cho phép |

## Hạn chế đã biết

- Môi trường Linux/CI **không chạy được Inventor** — chỉ compile với stub.
- Balloon tự động cho assembly chưa gắn đầy đủ (phụ thuộc template); có thể gắn tay sau khi tạo.
- Xuất DXF bản vẽ dùng `SaveAs` theo phần mở rộng; một số cấu hình Inventor cần Translator DXF được bật.
- Flat pattern chỉ áp dụng chi tiết **sheet metal**; part đặc bị bỏ qua (ghi trong log).
- Scale “fit” làm tròn về tỷ lệ kỹ thuật gần đúng, không phải tối ưu hình học tuyệt đối.
- Ribbon chỉ tạo khi `firstTime=true`; nếu tab mất sau khi reset UI, unload/load lại add-in trong Add-In Manager.

## Giấy phép

- Mã nguồn add-in: **MIT** (xem `LICENSE`).
- **ClosedXML** — xuất `.xlsx` (MIT).
