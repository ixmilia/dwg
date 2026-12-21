using System.Collections.Generic;

namespace IxMilia.Dwg.Objects
{
    public partial class DwgLeader
    {
        internal DwgHandleReference _associatedAnnotationHandleReference;
        internal DwgHandleReference _dimStyleHandleReference;

        public DwgObject? Annotation { get; set; }

        public DwgDimStyle DimensionStyle { get; set; } = new DwgDimStyle();

        internal override IEnumerable<DwgObject> ChildItems
        {
            get
            {
                if (Annotation is not null)
                {
                    yield return Annotation;
                }

                yield return DimensionStyle;
            }
        }

        internal override void ReadPostData(BitReader reader, DwgVersionId version)
        {
            if (version >= DwgVersionId.R14)
            {
                _associatedAnnotationHandleReference = reader.Read_H();
                if (_associatedAnnotationHandleReference.Code != DwgHandleReferenceCode.SoftOwner && !(version >= DwgVersionId.R2000 && _associatedAnnotationHandleReference.HandleOrOffset == 0))
                {
                    throw new DwgReadException("Incorrect associated annotation handle code");
                }
            }

            _dimStyleHandleReference = reader.Read_H();
            if (_dimStyleHandleReference.Code != DwgHandleReferenceCode.SoftOwner)
            {
                throw new DwgReadException("Incorrect dimension style handle code");
            }
        }

        internal override void OnAfterEntityRead(BitReader reader, DwgObjectCache objectCache, DwgVersionId version)
        {
            if (version >= DwgVersionId.R14)
            {
                var annotationHandle = ResolveHandleReference(_associatedAnnotationHandleReference);
                Annotation = version >= DwgVersionId.R2000 && annotationHandle.IsNull
                    ? null
                    : objectCache.GetObject(reader, annotationHandle);
            }

            DimensionStyle = objectCache.GetObject<DwgDimStyle>(reader, ResolveHandleReference(_dimStyleHandleReference));
        }

        internal override void OnBeforeEntityWrite(DwgVersionId version)
        {
            if (version == DwgVersionId.R14)
            {
                if (Annotation is null)
                {
                    throw new DwgWriteException("Leader annotation cannot be null in R14 DWG files.");
                }

                _associatedAnnotationHandleReference = Annotation.MakeHandleReference(DwgHandleReferenceCode.SoftOwner);
            }
            else if (version >= DwgVersionId.R2000)
            {
                _associatedAnnotationHandleReference = (Annotation?.Handle ?? default(DwgHandle)).MakeHandleReference(DwgHandleReferenceCode.SoftOwner);
            }

            _dimStyleHandleReference = DimensionStyle.MakeHandleReference(DwgHandleReferenceCode.SoftOwner);
        }

        internal override void WritePostData(BitWriter writer, DwgVersionId version)
        {
            if (version >= DwgVersionId.R14)
            {
                writer.Write_H(_associatedAnnotationHandleReference);
            }

            writer.Write_H(_dimStyleHandleReference);
        }
    }
}
