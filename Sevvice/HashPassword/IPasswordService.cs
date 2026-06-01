using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ban_Caffee.Sevvice.HashPassword
{
    public interface IPasswordService
    {
        string HashPassword(string PassWord);
        bool VerifyPassword(string PassWord, string hashPassword);
    }
}