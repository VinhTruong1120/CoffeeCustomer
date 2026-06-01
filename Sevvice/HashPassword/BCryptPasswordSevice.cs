using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.AccessControl;
using System.Threading.Tasks;

namespace Ban_Caffee.Sevvice.HashPassword
{
    public class BCryptPasswordSevice : IPasswordService
    {
        private readonly int _workFactor;
        public BCryptPasswordSevice(int workFactor)
        {
            _workFactor=workFactor;
        }
        public string HashPassword(string PassWord)
        {
            return BCrypt.Net.BCrypt.HashPassword(PassWord.Trim(), _workFactor);
        }

        public bool VerifyPassword(string PassWord, string hashPassword)
        {
            return BCrypt.Net.BCrypt.Verify(PassWord.Trim(),hash: hashPassword);
        }
    }
}