using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.CustomExceptions
{
    /// <summary>
    /// тип ошибки "объект не найден в БД"
    /// </summary>
    public class NotFoundException:Exception
    {
        public NotFoundException(string? message) : base(message)
        {

        }
    }
}
