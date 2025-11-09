using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NdiCtTelopApp
{
    public class ThumnailTouchEvArg
    {
        public int Index { get; set; } = 0;

        public ThumnailTouchEvArg() { }

        public ThumnailTouchEvArg(int index)
        {
            Index = index;
        }
    }
}
