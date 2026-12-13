using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.CustomExceptions
{
    /// <summary>
    /// 
    /// </summary>
    public class ConflictException: Exception
    {
        public ConflictException(string message) : base(message)
        {
        }
    }
}
