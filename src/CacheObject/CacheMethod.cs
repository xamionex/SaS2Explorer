using SaS2Explorer.Utility;
using SaS2Explorer.Inspectors;

namespace SaS2Explorer.CacheObject
{
    public class CacheMethod : CacheMember
    {
        public MethodInfo MethodInfo { get; }
        public override Type DeclaringType => MethodInfo.DeclaringType;
        public override bool CanWrite => false;
        public override bool IsStatic => MethodInfo.IsStatic;

        public override bool ShouldAutoEvaluate => false;

        public CacheMethod(MethodInfo mi)
        {
            this.MethodInfo = mi;
        }

        public override void SetInspectorOwner(ReflectionInspector inspector, MemberInfo member)
        {
            base.SetInspectorOwner(inspector, member);

            Arguments = MethodInfo.GetParameters();
            if (MethodInfo.IsGenericMethod)
                GenericArguments = MethodInfo.GetGenericArguments();
        }

        protected override object TryEvaluate()
        {
            try
            {
                MethodInfo methodInfo = MethodInfo;
                if (methodInfo.IsGenericMethod && methodInfo.IsGenericMethodDefinition)
                    methodInfo = methodInfo.MakeGenericMethod(new Type[0]);

                object ret;
                if (HasArguments)
                {
                    object[] args = ParseArgs();
                    if (args == null)
                    {
                        LastException = new Exception("Arguments could not be parsed.");
                        return null;
                    }
                    ret = methodInfo.Invoke(DeclaringInstance, args);
                }
                else
                    ret = methodInfo.Invoke(DeclaringInstance, ArgumentUtility.EmptyArgs);
                LastException = null;
                return ret;
            }
            catch (Exception ex)
            {
                LastException = ex;
                return null;
            }
        }

        protected override void TrySetValue(object value) => throw new NotImplementedException("You can't set a method");
    }
}
