using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace mini_project.Models
{
    [Table("OTP_VERIFICATION")]
    public class OtpVerification
    {
        [Key]
        public int otp_id { get; set; }
        public int user_id { get; set; }
        public string otp_code { get; set; }
        public DateTime expiry_time { get; set; }
        public bool is_verified { get; set; }
    }
}
