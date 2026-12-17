# Loading — chỉ báo đang tải (`ui:Loading`, `ui:LoadingScreen`)

- `ui:Loading`: chỉ báo hoạt ảnh, 9 kiểu có sẵn (`Mode`).
- `ui:LoadingScreen`: lớp phủ bọc nội dung; khi `IsActive` thì che nội dung bằng chỉ báo + thông báo.

## Khai báo namespace

```xml
xmlns:ui="clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom"
xmlns:enums="clr-namespace:Contellation.Custom.Enums;assembly=Contellation.Custom"
```

Merge `Generic/Contellation.xaml` như các control khác (đã gồm `Loading.xaml` và `LoadingScreen.xaml`).

## `ui:Loading`

| Thuộc tính | Kiểu | Mặc định | Mô tả |
|---|---|---|---|
| `IsActive` | `bool` | `true` | Chạy / dừng (ẩn) hoạt ảnh. |
| `Mode` | `LoadingMode` | `Wave` | Kiểu có sẵn: `Wave`, `Arc`, `Arcs`, `ArcsRing`, `DoubleBounce`, `FlipPlane`, `Pulse`, `Ring`, `ThreeDots`. |
| `Size` | `double` | theo kiểu (16 / 20 / 25 / 40) | Cỡ chỉ báo. Kiểu tròn/vuông: Width = Height = Size; kiểu ngang (`Wave`, `ThreeDots`): Height = Size. |
| `Foreground` | `Brush` | `C_AccentBrush` | Màu chỉ báo (theo chủ đề). |
| `SpeedRatio` | `double` | `1` | Tốc độ hoạt ảnh. |

```xml
<ui:Loading />                                          <!-- Wave mặc định -->
<ui:Loading Mode="Ring" Size="24" />
<ui:Loading Mode="Pulse" Foreground="OrangeRed" SpeedRatio="1.5" />
<ui:Loading Mode="ThreeDots" IsActive="{Binding IsBusy}" />
```

### Dùng style mặc định của thư viện

Mỗi kiểu có một style có khoá dùng độc lập (không cần đặt `Mode`) và một template có khoá:

| Kiểu | Style | Template |
|---|---|---|
| Wave | `DefaultLoadingWaveStyle` | `LoadingWaveTemplate` |
| Arc | `DefaultLoadingArcStyle` | `LoadingArcTemplate` |
| Arcs | `DefaultLoadingArcsStyle` | `LoadingArcsTemplate` |
| ArcsRing | `DefaultLoadingArcsRingStyle` | `LoadingArcsRingTemplate` |
| DoubleBounce | `DefaultLoadingDoubleBounceStyle` | `LoadingDoubleBounceTemplate` |
| FlipPlane | `DefaultLoadingFlipPlaneStyle` | `LoadingFlipPlaneTemplate` |
| Pulse | `DefaultLoadingPulseStyle` | `LoadingPulseTemplate` |
| Ring | `DefaultLoadingRingStyle` | `LoadingRingTemplate` |
| ThreeDots | `DefaultLoadingThreeDotsStyle` | `LoadingThreeDotsTemplate` |

Ngoài ra: `DefaultLoadingStyle` (style ngầm định, đổi template theo `Mode`) và `DefaultLoadingBaseStyle` (màu, căn giữa, Width/Height theo `Size`).
Khoá cũ `LoadingRingStyle`, `LoadingWaveStyle`, ... vẫn dùng được (nay trỏ về `DefaultLoading…Style`).

```xml
<ui:Loading Style="{StaticResource DefaultLoadingRingStyle}" Size="32" />
```

```csharp
loading.Style = (Style)FindResource(Loading.GetDefaultStyleKey(LoadingMode.Pulse));       // "DefaultLoadingPulseStyle"
loading.Template = (ControlTemplate)FindResource(Loading.GetDefaultTemplateKey(LoadingMode.Ring)); // "LoadingRingTemplate"
```

### Thêm style riêng từ bên ngoài

Style/Template của người dùng luôn được ưu tiên (đặt trực tiếp > `Style` riêng > style mặc định).

```xml
<!-- Chỉ đổi màu/cỡ, giữ kiểu có sẵn -->
<Style x:Key="BigRedRing" TargetType="ui:Loading" BasedOn="{StaticResource DefaultLoadingRingStyle}">
    <Setter Property="Foreground" Value="{DynamicResource C_ErrorBrush}" />
    <Setter Property="Size" Value="64" />
</Style>

<!-- Kiểu hoàn toàn mới: tự viết template; đặt PART_Border + VisualState "Active"/"Inactive" để IsActive/SpeedRatio hoạt động -->
<Style x:Key="MySpinner" TargetType="ui:Loading" BasedOn="{StaticResource DefaultLoadingBaseStyle}">
    <Setter Property="Size" Value="32" />
    <Setter Property="Template">
        <Setter.Value>
            <ControlTemplate TargetType="ui:Loading">
                <Border x:Name="PART_Border" Background="{TemplateBinding Background}">
                    <VisualStateManager.VisualStateGroups>
                        <VisualStateGroup x:Name="ActiveStates">
                            <VisualState x:Name="Inactive" />
                            <VisualState x:Name="Active">
                                <Storyboard RepeatBehavior="Forever">
                                    <DoubleAnimation Storyboard.TargetName="Rot" Storyboard.TargetProperty="Angle"
                                                     From="0" To="360" Duration="0:0:1" />
                                </Storyboard>
                            </VisualState>
                        </VisualStateGroup>
                    </VisualStateManager.VisualStateGroups>
                    <Ellipse Stroke="{TemplateBinding Foreground}" StrokeThickness="3" StrokeDashArray="3 2"
                             RenderTransformOrigin="0.5,0.5">
                        <Ellipse.RenderTransform>
                            <RotateTransform x:Name="Rot" />
                        </Ellipse.RenderTransform>
                    </Ellipse>
                </Border>
            </ControlTemplate>
        </Setter.Value>
    </Setter>
</Style>

<!-- Đổi mặc định cho cả ứng dụng (App.xaml, sau khi merge Generic/Contellation.xaml) -->
<Style TargetType="ui:Loading" BasedOn="{StaticResource DefaultLoadingStyle}">
    <Setter Property="Mode" Value="Ring" />
</Style>
```

## Tiến độ phần trăm (theo số lượng hoặc dung lượng)

Đặt `IsIndeterminate="False"` → chỉ báo chuyển sang **vòng** (mặc định) hoặc **thanh** hiển thị tiến độ `Value / Maximum`.
Áp dụng cho style ngầm định, mọi `DefaultLoading{Mode}Style` và mọi style `BasedOn="{StaticResource DefaultLoadingBaseStyle}"`.

| Thuộc tính | Kiểu | Mặc định | Mô tả |
|---|---|---|---|
| `IsIndeterminate` | `bool` | `true` | `false` = hiện tiến độ. |
| `Value` | `double` | `0` | Đã xong: số mục / số byte / phần trăm. |
| `Maximum` | `double` | `100` | Tổng. |
| `ProgressUnit` | `LoadingProgressUnit` | `Percent` | `Percent` → "42%"; `Count` → "42 / 100 (42%)"; `Bytes` → "12.3 MB / 50 MB (24%)" (cơ số 1024). |
| `ProgressShape` | `LoadingProgressShape` | `Ring` | `Ring`: % ở giữa vòng, chữ phụ ở dưới; `Bar`: thanh ngang + chữ ở dưới. |
| `ProgressTextFormat` | `string?` | `null` | Định dạng riêng: `{0}` = phần trăm (số), `{1}` = Value, `{2}` = Maximum (đã định dạng theo đơn vị), `{3}` = "42%". |
| `ShowProgressText` | `bool` | `true` | Ẩn/hiện chữ. |
| `ProgressThickness` | `double` | `4` | Độ dày vòng / chiều cao thanh. |
| `Percentage` *(chỉ đọc)* | `double` | | 0..100. |
| `Progress` *(chỉ đọc)* | `double` | | 0..1. |
| `PercentageText`, `DetailText`, `ProgressText` *(chỉ đọc)* | `string` | | Chữ đã định dạng – dùng khi tự viết template. |

```xml
<!-- Theo phần trăm -->
<ui:Loading IsIndeterminate="False" Value="{Binding Percent}" />

<!-- Theo số lượng: "42 / 100 (42%)" -->
<ui:Loading IsIndeterminate="False" ProgressUnit="Count" Value="{Binding Done}" Maximum="{Binding Total}" />

<!-- Theo dung lượng, dạng thanh: "12.3 MB / 50 MB (24%)" -->
<ui:Loading IsIndeterminate="False" ProgressUnit="Bytes" ProgressShape="Bar" Width="240"
            Value="{Binding BytesReceived}" Maximum="{Binding TotalBytes}" />

<!-- Chữ tuỳ ý -->
<ui:Loading IsIndeterminate="False" ProgressUnit="Bytes" ProgressTextFormat="Đã tải {1} / {2} – {0:0.0}%" ... />

<!-- Chưa biết tổng → quay lại hoạt ảnh -->
<ui:Loading Mode="Ring" IsIndeterminate="{Binding TotalUnknown}" Value="{Binding Done}" Maximum="{Binding Total}" />

<!-- Style có sẵn dùng độc lập -->
<ui:Loading Style="{StaticResource DefaultLoadingProgressBarStyle}" Value="{Binding Done}" Maximum="{Binding Total}" ProgressUnit="Count" />
```

Lớp phủ cũng hiện được tiến độ (các thuộc tính trên có cả ở `ui:LoadingScreen`):

```xml
<ui:LoadingScreen IsActive="{Binding IsBusy}" Text="Đang tải tệp..."
                  IsIndeterminate="False" ProgressUnit="Bytes"
                  Value="{Binding BytesReceived}" Maximum="{Binding TotalBytes}">
    <ui:DataGrid ItemsSource="{Binding Items}" />
</ui:LoadingScreen>
```

Không dùng MVVM: `IProgress<double> p = loading.CreateProgress();` rồi `p.Report(x)` từ luồng nền (tự về luồng UI).
Dùng lại định dạng ở chỗ khác: `Loading.FormatBytes(12_900_000)` → "12.3 MB", `Loading.FormatCount(12345)` → "12,345" (theo culture).

Tự viết template tiến độ: dùng `controls:LoadingProgressVisual` (`Shape`, `Progress`, `Thickness`, `Fill`, `TrackBrush`) hoặc bind vào `Progress`/`ProgressText`.
Template có sẵn: `LoadingProgressRingTemplate`, `LoadingProgressBarTemplate`. Style: `DefaultLoadingProgressRingStyle`, `DefaultLoadingProgressBarStyle`.

Lưu ý: ở chế độ tiến độ, `Mode` không có tác dụng (mọi kiểu dùng chung vòng/thanh); `Size` là đường kính vòng (mặc định 40).

## `ui:LoadingScreen` (lớp phủ)

| Thuộc tính | Kiểu | Mặc định | Mô tả |
|---|---|---|---|
| `Content` | `object` | - | Nội dung bị che khi đang tải. |
| `IsActive` | `bool` | `false` | Hiện lớp phủ (chặn chuột/bàn phím tới nội dung). Mặc định hai chiều. |
| `Text` | `string?` | `null` | Thông báo dưới chỉ báo; trống thì ẩn. |
| `Mode` | `LoadingMode` | `Ring` | Kiểu chỉ báo có sẵn. |
| `Size` | `double` | `NaN` | Cỡ chỉ báo; `NaN` = cỡ mặc định của kiểu. |
| `SpeedRatio` | `double` | `1` | Tốc độ hoạt ảnh. |
| `IndicatorBrush` | `Brush` | `C_AccentBrush` | Màu chỉ báo. |
| `IndicatorStyle` | `Style?` | `null` | Style cho chỉ báo bên trong: style riêng hoặc `DefaultLoading…Style`. |
| `Background` | `Brush` | `Col_OverlayBrush` | Màu lớp phủ. |
| `Foreground` | `Brush` | `C_TextPrimaryBrush` | Màu chữ `Text`. |

```xml
<ui:LoadingScreen IsActive="{Binding IsBusy}" Text="Đang tải dữ liệu..." Mode="Ring" Size="48">
    <ui:DataGrid ItemsSource="{Binding Items}" />
</ui:LoadingScreen>

<!-- Chỉ báo theo style riêng -->
<ui:LoadingScreen IsActive="{Binding IsBusy}" IndicatorStyle="{StaticResource MySpinner}" />
```

Style mặc định: `DefaultLoadingScreenStyle` (có thể `BasedOn` hoặc thay `Template`; template cần `PART_Indicator` kiểu `ui:Loading` để `Size`/`IndicatorStyle` có tác dụng).

## Chuyển từ cách cũ

- Style `Loading…Style` cũ chỉ chạy khi `Mode` trùng kiểu (template nằm trong Trigger) → nay dùng độc lập được.
- Style ngầm định cũ ghép bằng `MultiStyle` khiến setter của Wave (Height = 25) đè lên mọi kiểu → đã bỏ; mỗi kiểu có cỡ riêng qua `Size`.
- `LoadingScreen` trước hiện `ProgressRing` cạnh `Content` (Content là thông báo). Nay `Content` là **nội dung bị che**, thông báo chuyển sang `Text`, bật bằng `IsActive`.
- `Arc`, `Arcs` vẽ bằng hình cố định nên `Size` chỉ đổi vùng chiếm chỗ, không phóng to hình; các kiểu còn lại co giãn theo `Size`.

## Chủ đề

Chỉ báo dùng `C_AccentBrush`, lớp phủ `Col_OverlayBrush`, chữ `C_TextPrimaryBrush` — đổi theo Light / Dark / HighContrast.
