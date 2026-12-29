// Thêm mới: Chuẩn hóa luồng nhận object từ UI -> MapObjectToClass<TInterface, TClass> -> kiểm tra hợp lệ bằng ClassValidator.
using BLL.Exceptions;
using BLL.Heplers;
using Contellation.Genaral.Heplers;

namespace Contellation.API.Extensions.Request
{
    public static class ApiRequestMapper
    {
        public static TInterface MapAndValidate<TInterface, TClass>(object? request)
            where TClass : class, TInterface, new()
        {
            if (request is null)
                throw new HrmBusinessException("Dữ liệu gửi lên không được để trống.", 400, "EMPTY_PAYLOAD");

            try
            {
                TInterface mapped = ObjectMapper.MapObjectToClass<TInterface, TClass>(request);
                HrmSecurityHelper.EnsureValid(mapped!);
                return mapped;
            }
            catch (HrmBusinessException)
            {
                throw;
            }
            catch (Exception)
            {
                throw new HrmBusinessException("Định dạng dữ liệu gửi lên không hợp lệ.", 400, "INVALID_PAYLOAD");
            }
        }
    }
}
