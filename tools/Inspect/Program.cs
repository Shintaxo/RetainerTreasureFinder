using System.Reflection;
using System.Runtime.Loader;
var dir=Path.GetFullPath(args[0]); AssemblyLoadContext.Default.Resolving += (_,n)=>File.Exists(Path.Combine(dir,n.Name+".dll"))?AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dir,n.Name+".dll")):null;
foreach(var an in new[]{"FFXIVClientStructs","Dalamud"}) { var a=AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(dir,an+".dll")); Console.WriteLine(a.FullName); foreach(var t in a.GetTypes().Where(t=>args.Skip(1).Any(x=>t.FullName!.EndsWith(x)))) {Console.WriteLine(t.FullName);foreach(var m in t.GetMembers(BindingFlags.Public|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly)) Console.WriteLine("  "+m);}}
