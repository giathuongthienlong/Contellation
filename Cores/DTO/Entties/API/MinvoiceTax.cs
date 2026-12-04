using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DTO.Entties.API
{
    public class MinvoiceTax
    {
        private string _ma_so_thue = string.Empty;
        /// <summary>
        /// ma_so_thue: Mã số thuế của người nộp thuế, 
        /// được sử dụng để xác định và quản lý thông tin thuế của người nộp thuế trong hệ thống hóa đơn điện tử (minvoice).
        /// </summary>
        public string ma_so_thue { get { return _ma_so_thue; } set { _ma_so_thue = value; } }

        private string _masothue_id = string.Empty;
        /// <summary>
        /// masothue_id: Mã số thuế ID của người nộp thuế,
        /// </summary>
        public string masothue_id { get { return _masothue_id; } set { _masothue_id = value; } }

        private string _ten_cty = string.Empty;
        /// <summary>
        /// ten_cty: Tên công ty của người nộp thuế,
        /// </summary>
        public string ten_cty { get { return _ten_cty; } set { _ten_cty = value; } }

        private string _dia_chi = string.Empty;
        /// <summary>
        /// dia_chi: Địa chỉ của người nộp thuế, 
        /// được sử dụng để lưu trữ thông tin về địa chỉ của người nộp thuế trong hệ thống hóa đơn điện tử (minvoice).
        /// </summary>
        public string dia_chi { get { return _dia_chi; } set { _dia_chi = value; } }

        private string _cqthuecap_tinh = string.Empty;
        /// <summary>
        /// cqthuecap_tinh: Cơ quan thuế cấp tỉnh quản lý người nộp thuế,
        /// </summary>
        public string cqthuecap_tinh { get { return _cqthuecap_tinh; } set { _cqthuecap_tinh = value; } }

        private string _cqthue_ql = string.Empty;
        /// <summary>
        /// cqthue_ql: Cơ quan thuế quản lý người nộp thuế,
        /// </summary>
        public string cqthue_ql { get { return _cqthue_ql; } set { _cqthue_ql = value; } }

        private string _nguoi_dai_dien = string.Empty;
        /// <summary>
        /// nguoi_dai_dien: Người đại diện của người nộp thuế,
        /// </summary>
        public string nguoi_dai_dien { get { return _nguoi_dai_dien; } set { _nguoi_dai_dien = value; } }

        private string _ngay_thanh_lap = string.Empty;
        /// <summary>
        /// ngay_thanh_lap: Ngày thành lập của người nộp thuế,
        /// </summary>
        public string ngay_thanh_lap { get { return _ngay_thanh_lap; } set { _ngay_thanh_lap = value; } }

        private string _tthai = string.Empty;
        /// <summary>
        /// tthai: Trạng thái của người nộp thuế,
        /// </summary>
        public string tthai { get { return _tthai; } set { _tthai = value; } }

        private string _ten_tthai = string.Empty;
        /// <summary>
        /// ten_tthai: Tên trạng thái của người nộp thuế,
        /// </summary>
        public string ten_tthai { get { return _ten_tthai; } set { _ten_tthai = value; } }

        private string _error = string.Empty;
        /// <summary>
        /// error: Trường này có thể được sử dụng để lưu trữ thông tin lỗi hoặc thông báo liên quan đến việc truy xuất hoặc xử lý dữ liệu của người nộp thuế trong hệ thống hóa đơn điện tử (minvoice).
        /// </summary>
        public string error { get { return _error; } set { _error = value; } }
    }
}
