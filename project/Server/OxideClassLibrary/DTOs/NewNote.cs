using System;
using System.Collections.Generic;
using System.Text;

namespace OxideClassLibrary.DTOs
{
    public class NewNote
    {
        public Guid UserId { get; set; }
        public string Title { get; set; } = null!;
        public Guid? CategoryId { get; set; }
    }
}
