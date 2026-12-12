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

namespace Kooboo.Web.Mvc
{
    /// <summary>
    /// 自动完成/级联下拉的数据源端点，仅供管理界面使用。
    /// 该类位于通用 Kooboo 类库，不能引用 Kooboo.CMS.Web 的授权特性，
    /// 因此在此做最小化的登录校验与类型白名单校验。
    /// </summary>
    public class AutoCompleteController : Controller
    {
        /// <summary>
        /// 未登录时直接返回 401，避免匿名用户借 dataSourceType 触发任意类型实例化。
        /// </summary>
        /// <param name="filterContext">当前授权上下文。</param>
        protected override void OnAuthorization(AuthorizationContext filterContext)
        {
            base.OnAuthorization(filterContext);
            if (filterContext.Result == null && !filterContext.HttpContext.User.Identity.IsAuthenticated)
            {
                filterContext.Result = new HttpUnauthorizedResult();
            }
        }

        public ActionResult Index(string dataSourceType, string term)
        {
            var type = ResolveDataSourceType(dataSourceType);
            var dataSource = (ISelectListDataSource)TypeActivator.CreateInstance(type);
            return Json(dataSource.GetSelectListItems(
                ControllerContext.RequestContext, term)
                    .Select(it => new { label = it.Text, category = it.Value }).ToArray(), JsonRequestBehavior.AllowGet);
        }

        public ActionResult Cascading(string dataSourceType, string term)
        {
            var type = ResolveDataSourceType(dataSourceType);
            var dataSource = (ISelectListDataSource)TypeActivator.CreateInstance(type);
            return Json(dataSource.GetSelectListItems(
                ControllerContext.RequestContext, term)
                    .Select(it => new { label = it.Text, value = it.Value }).ToArray(), JsonRequestBehavior.AllowGet);
        }

        /// <summary>
        /// 解析并校验数据源类型，只允许 ISelectListDataSource 的实现，
        /// 防止 Type.GetType 演变为任意类型实例化入口。
        /// </summary>
        /// <param name="dataSourceType">请求传入的类型全名。</param>
        /// <returns>通过校验的类型。</returns>
        /// <exception cref="ArgumentNullException">dataSourceType 为空时抛出。</exception>
        /// <exception cref="Exception">类型不存在，或未实现 ISelectListDataSource 时抛出。</exception>
        private static Type ResolveDataSourceType(string dataSourceType)
        {
            if (string.IsNullOrEmpty(dataSourceType))
            {
                throw new ArgumentNullException("The dataSourceType can not be null.");
            }
            var type = Type.GetType(dataSourceType);
            if (type == null)
            {
                throw new Exception(string.Format("The type of \"{0}\" can not be found.", dataSourceType));
            }
            if (!typeof(ISelectListDataSource).IsAssignableFrom(type))
            {
                throw new Exception(string.Format("The type of \"{0}\" is not a valid data source.", dataSourceType));
            }
            return type;
        }
    }
}
