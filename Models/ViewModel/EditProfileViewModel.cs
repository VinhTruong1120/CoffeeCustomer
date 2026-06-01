using System.ComponentModel.DataAnnotations;

namespace Ban_Caffee.Models.ViewModel
{
    public class EditProfileViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        [Display(Name = "Họ và tên")]
        public string? FullName { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
        [Display(Name = "Số điện thoại")]
        public string? Phone { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ")]
        [Display(Name = "Địa chỉ nhận hàng")]
        public string? Address { get; set; }

        // Email thường dùng để đăng nhập nên ta chỉ cho xem, không cho sửa ở form này
        [Display(Name = "Email")]
        public string? Email { get; set; }
    }
}
