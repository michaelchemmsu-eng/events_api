using Domain.CustomExceptions;
using System.ComponentModel.DataAnnotations;

namespace Domain.Entities
{
    /// <summary>
    /// базовый класс модели
    /// </summary>
    public class Event
    {
        public Guid Id { get; set; }
        /// <summary>
        /// заголовок
        /// </summary>
        public string Title { get; set; }
        /// <summary>
        /// Описание события
        /// </summary>
        public string? Description { get; set; }
        /// <summary>
        /// дата начала события
        /// </summary>
        public DateTime StartAt { get; set; }
        /// <summary>
        /// дата окончания события
        /// </summary>
        public DateTime EndAt { get; set; }

        /// <summary>
        /// общее количество мест на событии, required
        /// </summary>
        public int TotalSeats { get; set; }

        /// <summary>
        /// текущее количество свободных мест 
        /// </summary>
        //  при создании равно TotalSeats
        public int AvailableSeats { get; set; }

        /// <summary>
        /// навигационное свойство
        /// </summary>
        public List<Booking> Bookings { get; set; } = new List<Booking>();


        //для EF Core при чтении данных из БД и последующей материализации
        private Event() 
        {
            Title = null!;
        }


        /// <summary>
        /// фабричный метод, EventDto - аргумент.
        /// </summary>
        /// <param name="eventDto"></param>
        /// <returns></returns>
        /// <exception cref="ValidationException"></exception>
        public static Event Create(
            string Title, 
            string? Description, 
            DateTime StartAt, 
            DateTime EndAt, 
            int TotalSeats)
        {
            if (TotalSeats <= 0)
            {
                throw new ValidationException("Validation error: TotalSeats must be a positive value");
            }

            if (EndAt <= StartAt)
            {
                throw new ValidationException("Validation error: End Time must be after Start Time");
            }

            return new Event
            {
                Id = Guid.NewGuid(),
                Title = Title,
                Description = Description,
                StartAt = StartAt,
                EndAt = EndAt,
                TotalSeats = TotalSeats,
                AvailableSeats = TotalSeats
            };
        }




        /// <summary>
        /// Метод для резервирования мест. Число мест для резервирования передается в параметр count типа int (по умолчанию 1).
        /// Уменьшает AvailableSeats на count и возвращает true, если места есть; возвращает false, если свободных мест недостаточно.
        /// </summary>
        /// <param name="count">число мест для запроса на резервирования. По умолчанию 1</param>
        /// <returns> возвращает false, если свободных мест недостаточно</returns>
        public void ReserveSeat()
        {
            if (AvailableSeats <= 0)
            {
                throw new NoAvailableSeatsException($"Нет доступных мест для события {this.Id}");
            }
            AvailableSeats--;
        }


        /// <summary>
        /// метод для освобождения мест при отклонении брони. параметр int count - число отклоненных мест, по умолчанию 1 
        /// </summary>
        /// <param name="count">число отклоненных мест. по умолчанию 1</param>

        public void ReleaseSeats(int count = 1) 
        {
            AvailableSeats += count;
        }

        /// <summary>
        /// обновить значения свойств Event из EventDto, если они не null. Используется в методе UpdateEventAsync сервиса EventService
        /// </summary>
        /// <param name="eventDto"></param>
        public void UpdateDetails(
            string title, 
            string? description, 
            DateTime startAt, 
            DateTime endAt, 
            int totalSeats)
        {
            if (endAt <= startAt)
                throw new ArgumentException("Дата окончания не может быть раньше или равна дате начала.");

            if (totalSeats <= 0)
                throw new ArgumentException("Количество мест должно быть больше 0.");

            Title = title;
            Description = description;
            StartAt = startAt;
            EndAt = endAt;
            TotalSeats = totalSeats;
        }



    }
}
