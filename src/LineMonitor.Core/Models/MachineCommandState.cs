namespace LineMonitor.Core.Models;

/// <summary>Trạng thái lệnh change-model của 1 máy.</summary>
public enum MachineCommandState
{
    None,     // Chưa gửi
    Sending,  // Đã gửi, chờ máy báo
    Running,  // Máy đã nhận, đang chạy
    Done,     // Xong
    Failed,   // Lỗi
    Skipped   // Bỏ qua (program khác LinkerKosanja)
}
