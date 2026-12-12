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
using System.Web;
using System.Web.Mvc;
using Kooboo.CMS.Web.Interoperability.MetaWeblog;

namespace Kooboo.CMS.Web.Areas.Contents.Controllers
{
    /// <summary>
    /// MetaWeblog 接口入口。凭据校验由 MetaWeblogAPIHandler 内部完成，
    /// 因此这里必须匿名可访问，不能依赖登录 Cookie。
    /// </summary>
    [System.Web.Mvc.AllowAnonymous]
    public class MetaweblogController : Controller
    {
        //
        // GET: /Contents/Metaweblog/

        public virtual ActionResult Index(string repositoryName)
        {
            IHttpHandler httpHandler = new MetaWeblogAPIHandler(repositoryName);
            httpHandler.ProcessRequest(System.Web.HttpContext.Current);
            return null;
        }

    }
}
