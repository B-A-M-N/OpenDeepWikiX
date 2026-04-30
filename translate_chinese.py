#!/usr/bin/env python3
import re, os

TRANSLATIONS = {
    "仓库凭据为空时不允许设置为私有": "Credentials are required when setting a repository to private",
    "请上传 ZIP 压缩包": "Please upload a ZIP archive",
    "目前仅支持 ZIP 压缩包导入": "Only ZIP archives are supported for import",
    "本地目录不存在": "Local directory does not exist",
    "仓库不存在": "Repository not found",
    "用户未登录": "User not logged in",
    "无权限修改此仓库": "You do not have permission to modify this repository",
    "无权限操作此仓库": "You do not have permission to operate on this repository",
    "服务器内部错误": "Internal server error",
    "仓库正在处理中，无法重新生成": "Repository is currently being processed and cannot be regenerated",
    "当前未配置允许导入的本地目录根路径": "Local directory import root path is not configured",
    "本地目录不在允许导入的白名单范围内": "Local directory is not in the allowed import whitelist",
    "部门名称已存在": "Department name already exists",
    "父部门不存在": "Parent department not found",
    "不能将自己设为父部门": "Cannot set self as parent department",
    "该部门下还有子部门，不能删除": "Cannot delete department that has sub-departments",
    "用户不存在": "User not found",
    "用户已在该部门中": "User is already in this department",
    "该仓库已分配给此部门": "Repository is already assigned to this department",
    "角色名称已存在": "Role name already exists",
    "系统角色不能修改": "System roles cannot be modified",
    "系统角色不能删除": "System roles cannot be deleted",
    "该角色下还有用户，不能删除": "Cannot delete role that still has users",
    "该邮箱已被注册": "This email is already registered",
    "系统用户不能删除": "System users cannot be deleted",
    "压缩包中未找到 SKILL.md": "SKILL.md not found in archive",
    "SKILL.md 缺少 name 字段": "SKILL.md missing 'name' field",
    "name 格式无效": "Invalid name format",
    "已存在同名 Skill": "A skill with this name already exists",
    "非法路径": "Invalid path",
    "未找到 Wiki 目录": "Wiki directory not found",
    "文档路径 '{normalizedPath}' 不存在": "Document path '{normalizedPath}' not found",
    "文档路径 '{normalizedPath}' 没有关联的文档内容": "Document path '{normalizedPath}' has no associated content",
    "文档内容不存在": "Document content not found",
    "仓库 '{org}/{repo}' 不存在": "Repository '{org}/{repo}' not found",
    "仓库分支不存在": "Repository branch not found",
    "仓库语言不存在": "Repository language not found",
    "JWT密钥未配置": "JWT secret key is not configured",
    "写入 MCP 使用日志失败: {ToolName}": "Failed to write MCP usage log: {ToolName}",
    "MCP 每日统计聚合完成: {Date}, {Count} 条提供商记录": "MCP daily statistics aggregated: {Date}, {Count} provider records",
    "MCP 每日统计聚合失败: {Date}": "MCP daily statistics aggregation failed: {Date}",
    "MCP 提供商已创建: {Name} ({Id})": "MCP provider created: {Name} ({Id})",
    "MCP 提供商已更新: {Name} ({Id})": "MCP provider updated: {Name} ({Id})",
    "MCP 提供商已删除: {Name} ({Id})": "MCP provider deleted: {Name} ({Id})",
    "WikiGeneratorOptions配置已从系统设置刷新": "WikiGeneratorOptions refreshed from system settings",
    "刷新WikiGeneratorOptions配置失败": "Failed to refresh WikiGeneratorOptions",
    "上传 Skill: {Name}": "Uploaded Skill: {Name}",
    "删除 Skill: {Name}": "Deleted Skill: {Name}",
    "发现 Skill: {Name}": "Discovered Skill: {Name}",
    "解析失败: {Path}": "Failed to parse: {Path}",
    "对话助手配置已更新: IsEnabled={IsEnabled}, Models={ModelCount}, MCPs={McpCount}, Skills={SkillCount}": "Chat assistant config updated: IsEnabled={IsEnabled}, Models={ModelCount}, MCPs={McpCount}, Skills={SkillCount}",
    "创建了新的对话助手配置": "Created new chat assistant configuration",
    "加载 .env 文件到 Configuration": "Load .env file into Configuration",
    "根据配置添加数据库服务": "Add database services based on configuration",
    "配置JWT": "Configure JWT",
    "添加JWT认证": "Add JWT authentication",
    "添加HttpClient": "Add HttpClient",
    "注册Git平台服务": "Register Git platform services",
    "配置 Repository Analyzer": "Configure Repository Analyzer",
    "配置 Wiki Generator": "Configure Wiki Generator",
    "注册 Prompt Plugin": "Register Prompt Plugin",
    "注册 Wiki Generator": "Register Wiki Generator",
    "注册缓存框架（默认内存实现）": "Register cache framework (default in-memory implementation)",
    "注册处理日志服务（使用 Singleton，因为它内部使用 IServiceScopeFactory 创建独立 scope）": "Register processing log service (using Singleton)",
    "注册管理端服务": "Register admin services",
    "注册动态配置管理器": "Register dynamic config manager",
    "注册推荐服务": "Register recommendation service",
    "注册用户资料服务": "Register user profile service",
    "注册翻译服务": "Register translation service",
    "配置增量更新选项": "Configure incremental update options",
    "注册增量更新服务": "Register incremental update service",
    "注册订阅者通知服务（空实现）": "Register subscriber notification service (null implementation)",
    "注册增量更新后台工作器": "Register incremental update background worker",
    "注册 Chat 系统服务": "Register Chat system services",
    "注册对话助手服务": "Register chat assistant service",
    "注册用户应用管理服务": "Register user application management service",
    "从数据库系统设置加载 AI 配置（覆盖环境变量/appsettings 的默认值）": "Load AI config from database system settings",
    "支持从当前目录或应用程序目录加载 .env 文件": "Supports loading .env file from current directory or application directory",
}

def translate_file(filepath):
    with open(filepath, 'r', encoding='utf-8') as f:
        content = f.read()
    original = content
    changes = 0
    for chinese, english in TRANSLATIONS.items():
        if chinese in content:
            content = content.replace(chinese, english)
            changes += 1
    if content != original:
        with open(filepath, 'w', encoding='utf-8') as f:
            f.write(content)
        return changes
    return 0

def main():
    pattern = re.compile(r'[一-鿿]+')
    total_changes = 0
    files_changed = 0
    for root, dirs, files in os.walk('src/OpenDeepWiki'):
        dirs[:] = [d for d in dirs if d not in ('.git', 'bin', 'obj', 'node_modules')]
        for f in files:
            if f.endswith('.cs'):
                fp = os.path.join(root, f)
                try:
                    if pattern.search(open(fp, 'r', encoding='utf-8').read()):
                        changes = translate_file(fp)
                        if changes > 0:
                            files_changed += 1
                            total_changes += changes
                            print(f"  {fp}: {changes} changes")
                except:
                    pass
    print(f"\nDone: {files_changed} files changed, {total_changes} total translations")

if __name__ == '__main__':
    main()
