using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LiteWeb
{
    public class WebElement
    {
        public bool Exists { get; set; }
        public string? Id { get; set; }
        public string? TagName { get; set; }
        public string? InnerText { get; set; }
        public string? Href { get; set; } // для ссылок
        public string? Src { get; set; }  // для изображений и фреймов
        public override string ToString() => Exists ? $"Found: <{TagName}>#{Id}" : "Not found";
    }
}
