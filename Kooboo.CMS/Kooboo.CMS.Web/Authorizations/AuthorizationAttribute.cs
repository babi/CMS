#region License
// 
// Copyright (c) 2013, Kooboo team
// 
// Licensed under the BSD License
// See the file LICENSE.txt for details.
// 
#endregion
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Web.Mvc;
using System.Web;
using System.Security.Principal;
using Kooboo.CMS.Sites.Models;
using System.Web.Routing;
using Kooboo.Web.Mvc;
namespace Kooboo.CMS.Web.Authorizations
{
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, Inherited = true, AllowMultiple = true)]
    public class RequiredLogOnAttribute : FilterAttribute, IAuthorizationFilter
    {
        public virtual void OnAuthorization(AuthorizationContext filterContext)
        {
            if (filterContext == null)
            {
                throw new ArgumentNullException("filterContext");
            }
            var requestContext = filterContext.RequestContext;
            var exclusiveFlag = "AuthorizationExclusive";
            var exclusive = requestContext.HttpContext.Items[exclusiveFlag] == null ? false : (bool)requestContext.HttpContext.Items[exclusiveFlag];
            if (!exclusive)
            {
                if (this.AuthorizeCore(filterContext.RequestContext))
                {
                    //HttpCachePolicyBase cache = filterContext.HttpContext.Response.Cache;
                    //cache.SetProxyMaxAge(new TimeSpan(0L));
                    //cache.AddValidationCallback(new HttpCacheValidateHandler(this.CacheValidateHandler), null);
                }
                else
                {
                    this.HandleUnauthorizedRequest(filterContext);
                }
            }
            requestContext.HttpContext.Items[exclusiveFlag] = Exclusive;
        }
        //private void CacheValidateHandler(HttpContext context, object data, ref HttpValidationStatus validationStatus)
        //{
        //    validationStatus = this.OnCacheAuthorization(new HttpContextWrapper(context));
        //}
        //protected virtual HttpValidationStatus OnCacheAuthorization(HttpContextBase httpContext)
        //{
        //    if (!this.AuthorizeCore(httpContext))
        //    {
        //        return HttpValidationStatus.IgnoreThisRequest;
        //    }
        //    return HttpValidationStatus.Valid;
        //}
        protected virtual void HandleUnauthorizedRequest(AuthorizationContext filterContext)
        {
            filterContext.Result = new HttpUnauthorizedResult();
        }

        protected virtual bool AuthorizeCore(RequestContext requestContext)
        {
            var userName = requestContext.HttpContext.User.Identity.Name;
            var authenticated = requestContext.HttpContext.User.Identity.IsAuthenticated;
            if (authenticated && RequiredAdministrator)
            {
                return Kooboo.CMS.Sites.Services.ServiceFactory.UserManager.IsAdministrator(userName);
            }
            else
            {
                if (Site.Current != null)
                {
                    authenticated = Kooboo.CMS.Sites.Services.ServiceFactory.UserManager.Authorize(Site.Current, userName);
                }

                return authenticated;
            }
        }
        public bool RequiredAdministrator { get; set; }
        public bool Exclusive { get; set; }
    }
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, Inherited = true, AllowMultiple = true)]
    public class AuthorizationAttribute : RequiredLogOnAttribute
    {
        protected override bool AuthorizeCore(RequestContext requestContext)
        {
            var authorized = base.AuthorizeCore(requestContext);
            if (authorized)
            {
                var permission = new Kooboo.CMS.Account.Models.Permission() { AreaName = this.AreaName, Group = this.Group, Name = this.Name };

                return requestContext.Authorize(permission);
            }
            else
            {
                return authorized;
            }
        }

        public string AreaName { get; set; }
        public string Group { get; set; }
        public string Name { get; set; }
    }

    /// <summary>
    /// 全局默认拒绝的授权过滤器。管理端命名空间下的控制器一律要求已登录并具备站点权限，
    /// 用于兜住"控制器忘记标注授权特性"的情况；需要匿名访问的入口用 [AllowAnonymous] 显式放行。
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, Inherited = true, AllowMultiple = false)]
    public class GlobalAuthorizationAttribute : FilterAttribute, IAuthorizationFilter
    {
        /// <summary>
        /// 纳入默认拒绝判定的管理端命名空间前缀。
        /// 前端控制器位于 Kooboo.CMS.Sites.Controllers，不在其中，保持匿名可访问。
        /// </summary>
        private static readonly string[] AdminNamespacePrefixes = new string[]
        {
            "Kooboo.CMS.Web.Areas.",
            "Kooboo.CMS.Modules.",
            "KoobooModule.Areas."
        };

        /// <summary>
        /// 明确排除的控制器类型全名。
        /// CacheController 是跨 AppDomain 的缓存失效通道，调用方不携带登录 Cookie，
        /// 纳入拦截会中断多站点缓存失效链路。
        /// </summary>
        private static readonly string[] ExcludedTypeNames = new string[]
        {
            "Kooboo.CMS.Web.Areas.Sites.Controllers.CacheController"
        };

        /// <summary>
        /// 初始化过滤器，并固定为最先执行。
        /// -1 是 FilterAttribute.Order 允许的最小值，也是 MVC 的默认值（setter 拒绝小于 -1 的值）。
        /// 过滤器排序先按 Order 升序、再按 Scope 升序，全局过滤器的 FilterScope.Global(=10)
        /// 小于控制器级(20)与动作级(30)，因此 Order 相同时本过滤器仍先执行。
        /// 后续的 [RequiredLogOn(Exclusive = true)]（Order 为 0 或 1）会关闭排在其后的授权过滤器，
        /// 本过滤器必须排在最前，否则会被静默跳过。
        /// </summary>
        public GlobalAuthorizationAttribute()
        {
            this.Order = -1;
        }

        /// <summary>
        /// 执行授权判定。
        /// </summary>
        /// <param name="filterContext">当前授权上下文。</param>
        /// <exception cref="ArgumentNullException">filterContext 为 null 时抛出。</exception>
        public void OnAuthorization(AuthorizationContext filterContext)
        {
            if (filterContext == null)
            {
                throw new ArgumentNullException("filterContext");
            }

            // 已有过滤器给出结果时不再重复处理
            if (filterContext.Result != null)
            {
                return;
            }

            var controllerType = filterContext.ActionDescriptor.ControllerDescriptor.ControllerType;
            if (!IsAdminController(controllerType))
            {
                return;
            }

            if (IsAllowAnonymous(filterContext))
            {
                return;
            }

            if (!AuthorizeCore(filterContext.RequestContext))
            {
                filterContext.Result = new HttpUnauthorizedResult();
            }
        }

        /// <summary>
        /// 判断控制器是否属于需要默认拒绝的管理端命名空间。
        /// </summary>
        /// <param name="controllerType">控制器类型。</param>
        /// <returns>属于管理端返回 true。</returns>
        protected virtual bool IsAdminController(Type controllerType)
        {
            if (controllerType == null)
            {
                return false;
            }

            var fullName = controllerType.FullName ?? string.Empty;
            for (var i = 0; i < ExcludedTypeNames.Length; i++)
            {
                if (string.Equals(fullName, ExcludedTypeNames[i], StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            var ns = controllerType.Namespace ?? string.Empty;
            for (var i = 0; i < AdminNamespacePrefixes.Length; i++)
            {
                if (ns.StartsWith(AdminNamespacePrefixes[i], StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 判断控制器或当前动作是否声明了 AllowAnonymous。
        /// </summary>
        /// <param name="filterContext">当前授权上下文。</param>
        /// <returns>声明匿名访问返回 true。</returns>
        protected virtual bool IsAllowAnonymous(AuthorizationContext filterContext)
        {
            if (filterContext.ActionDescriptor.ControllerDescriptor.IsDefined(typeof(AllowAnonymousAttribute), true))
            {
                return true;
            }

            var reflectedAction = filterContext.ActionDescriptor as ReflectedActionDescriptor;
            if (reflectedAction != null && reflectedAction.MethodInfo.IsDefined(typeof(AllowAnonymousAttribute), true))
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// 校验登录状态与站点级权限。
        /// </summary>
        /// <param name="requestContext">当前请求上下文。</param>
        /// <returns>通过返回 true。</returns>
        protected virtual bool AuthorizeCore(RequestContext requestContext)
        {
            var user = requestContext.HttpContext.User;
            if (user == null || user.Identity == null || !user.Identity.IsAuthenticated)
            {
                return false;
            }

            var userName = user.Identity.Name;
            var userManager = Kooboo.CMS.Sites.Services.ServiceFactory.UserManager;

            if (userManager.IsAdministrator(userName))
            {
                return true;
            }

            // Site.Current 由 AreaControllerBase.Initialize 依据请求中的 siteName 解析
            var site = Site.Current;
            return userManager.Authorize(site, userName);
        }
    }
}
