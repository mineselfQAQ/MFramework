using System.Collections.Generic;
using XLua;
using UnityEngine;

namespace MFrameworkCSTests.Sort11
{
    public class Sort1<T>
    {
        public void Sort(IList<T> list, IComparer<T> comparer)
        {

        }
    }
}


[LuaCallCSharp]
public class Player
{
    public int hp = 100;

    public void AddHp(int v)
    {
        hp += v;
    }
}
