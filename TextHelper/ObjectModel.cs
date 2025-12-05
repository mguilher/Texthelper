using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TextHelper
{
    public class ObjectModel
    {
        public string Name { get; set; }
        public string Namespace { get; set; }
        public string Access { get; set; }
        public string Definition { get; set; }
        public string Description { get; set; }
        public List<PropertyModel> Properties { get; set; } = new List<PropertyModel>();
    }
}
