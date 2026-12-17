using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.CustomExceptions
{
    public class EventHasLinkedBookingException:Exception
    {
        public EventHasLinkedBookingException(Guid eventId): base
            ($"Невозможно удалить событие с ID {eventId}, так как на него уже существуют бронирования.") 
        { }
    }
}
