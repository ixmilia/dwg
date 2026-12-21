using System;
using System.Collections.Generic;
using IxMilia.Dwg.Objects;

namespace IxMilia.Dwg
{
    internal static class DwgEntityHelpers
    {
        public static Tuple<double, double, double> ReadR2000Scale(BitReader reader)
        {
            switch (reader.Read_BB())
            {
                case 3:
                    return Tuple.Create(1.0, 1.0, 1.0);
                case 1:
                    {
                        var y = reader.Read_DD(1.0);
                        var z = reader.Read_DD(1.0);
                        return Tuple.Create(1.0, y, z);
                    }
                case 2:
                    {
                        var x = reader.Read_RD();
                        return Tuple.Create(x, x, x);
                    }
                default:
                    {
                        var x = reader.Read_RD();
                        var y = reader.Read_DD(x);
                        var z = reader.Read_DD(x);
                        return Tuple.Create(x, y, z);
                    }
            }
        }

        public static void WriteR2000Scale(BitWriter writer, double x, double y, double z)
        {
            if (x == 1.0 && y == 1.0 && z == 1.0)
            {
                writer.Write_BB(3);
            }
            else if (x == y && x == z)
            {
                writer.Write_BB(2);
                writer.Write_RD(x);
            }
            else if (x == 1.0)
            {
                writer.Write_BB(1);
                writer.Write_DD(y, 1.0);
                writer.Write_DD(z, 1.0);
            }
            else
            {
                writer.Write_BB(0);
                writer.Write_RD(x);
                writer.Write_DD(y, x);
                writer.Write_DD(z, x);
            }
        }

        public static List<DwgObject> FlattenAndAssignPointersForWrite(IList<DwgEntity> entities)
        {
            var seenHandles = new HashSet<DwgHandle>();
            var flatList = new List<DwgObject>();
            for (int i = 0; i < entities.Count; i++)
            {
                var currentEntity = entities[i];
                AddChildItemsToList(currentEntity, seenHandles, flatList);

                var previousEntity = i == 0
                    ? null
                    : entities[i - 1];
                var nextEntity = i == entities.Count - 1
                    ? null
                    : entities[i + 1];
                currentEntity.PreviousEntityHandle = currentEntity.GetHandleToObject(previousEntity, DwgHandleReferenceCode.HardPointer);
                currentEntity.NextEntityHandle = currentEntity.GetHandleToObject(nextEntity, DwgHandleReferenceCode.HardPointer);
            }

            return flatList;
        }

        private static void AddChildItemsToList(DwgObject obj, HashSet<DwgHandle> seenHandles, IList<DwgObject> objects)
        {
            if (seenHandles.Add(obj.Handle))
            {
                objects.Add(obj);
                foreach (var child in obj.ChildItems)
                {
                    if (seenHandles.Add(child.Handle))
                    {
                        objects.Add(child);
                        AddChildItemsToList(child, seenHandles, objects);
                    }
                }
            }
        }

        public static bool HasFlag(int flags, int mask)
        {
            return (flags & mask) == mask;
        }

        public static int WithFlag(bool value, int flags, int mask)
        {
            if (value)
            {
                return flags | mask;
            }
            else
            {
                return flags & ~mask;
            }
        }

        public static IEnumerable<TEntity> EntitiesFromHandlePointer<TEntity>(DwgObjectCache objectCache, BitReader reader, DwgHandle initialHandle, DwgHandleReference startHandleReference)
            where TEntity : DwgEntity
        {
            var result = new List<TEntity>();
            var currentEntityHandle = initialHandle.ResolveHandleReference(startHandleReference);
            while (!currentEntityHandle.IsNull)
            {
                var entity = objectCache.GetObject<TEntity>(reader, currentEntityHandle);
                result.Add(entity);
                currentEntityHandle = entity.ResolveHandleReference(entity.NextEntityHandle);
            }

            return result;
        }

        public static void PopulateEntityPointers<TEntity>(IList<TEntity> entities, ref DwgHandleReference firstEntityHandle, ref DwgHandleReference lastEntityHandle, DwgLayer? layerToAssign = null)
            where TEntity : DwgEntity
        {
            for (int i = 0; i < entities.Count; i++)
            {
                var currentEntity = entities[i];
                if (layerToAssign != null)
                {
                    currentEntity.Layer = layerToAssign;
                }

                var previousEntity = i == 0
                    ? null
                    : entities[i - 1];
                var nextEntity = i == entities.Count - 1
                    ? null
                    : entities[i + 1];
                currentEntity.PreviousEntityHandle = currentEntity.GetHandleToObject(previousEntity, DwgHandleReferenceCode.HardPointer);
                currentEntity.NextEntityHandle = currentEntity.GetHandleToObject(nextEntity, DwgHandleReferenceCode.HardPointer);
            }

            if (entities.Count == 0)
            {
                firstEntityHandle = new DwgHandleReference(DwgHandleReferenceCode.HardPointer, 0);
                lastEntityHandle = new DwgHandleReference(DwgHandleReferenceCode.HardPointer, 0);
            }
            else
            {
                firstEntityHandle = entities[0].MakeHandleReference(DwgHandleReferenceCode.HardPointer);
                lastEntityHandle = entities[entities.Count - 1].MakeHandleReference(DwgHandleReferenceCode.HardPointer);
            }
        }
    }
}
