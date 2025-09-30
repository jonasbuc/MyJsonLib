using System;
using System.Collections.Generic;

namespace ReflectionLib
{
    // Abstract base class
    public abstract class Person
    {
        public string Name { get; set; }
        public int BirthOfYear { get; set; }

        public int Age => DateTime.Now.Year - BirthOfYear;

        protected Person() { } // Needed for reflection / deserialization

        protected Person(string name, int birthOfYear)
        {
            Name = name;
            BirthOfYear = birthOfYear;
        }
    }

    // Clerk inherits Person
    public class Clerk : Person
    {
        public List<string> Skills { get; set; }

        public Clerk() : base()
        {
            Skills = new List<string>();
        }

        public Clerk(string name, int birthOfYear) : base(name, birthOfYear)
        {
            Skills = new List<string>();
        }
    }

    // Manager inherits Person
    public class Manager : Person
    {
        public List<Person> Employees { get; set; }

        public Manager() : base()
        {
            Employees = new List<Person>();
        }

        public Manager(string name, int birthOfYear) : base(name, birthOfYear)
        {
            Employees = new List<Person>();
        }
    }
}
