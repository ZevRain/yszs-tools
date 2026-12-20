# 元素之诗工具箱扩展包

把后缀为 `.yszext` 或 `.json` 的扩展文件放进本目录，工具箱会自动在侧边栏新增对应栏目。程序运行期间会每约 1.2 秒检查一次目录，因此放入、修改或删除文件后不需要重启。

## 最小示例

将下面的内容保存为 `my-tool.yszext`：

```json
{
  "schemaVersion": 1,
  "id": "my-tool",
  "title": "我的工具",
  "subtitle": "工具栏目的简短说明",
  "icon": "★",
  "sections": [
    {
      "title": "说明",
      "content": "这里显示扩展正文。",
      "bullets": [
        "第一条要点",
        "第二条要点"
      ],
      "links": [
        {
          "title": "打开 GitHub",
          "url": "https://github.com/ZevRain/yszs-tools"
        }
      ]
    }
  ]
}
```

完整的未启用示例见 `example.yszext.example`。

## 字段

| 字段 | 必填 | 说明 |
| --- | --- | --- |
| `schemaVersion` | 是 | 当前固定为 `1` |
| `id` | 是 | 唯一 ID，只允许字母、数字、点、下划线、连字符 |
| `title` | 是 | 侧边栏与页面标题，最多 20 个字符 |
| `subtitle` | 否 | 页面副标题，最多 200 个字符 |
| `icon` | 否 | MDL2 四位/五位十六进制代码（如 `E8FD`）或 1 至 2 个符号（如 `★`） |
| `enabled` | 否 | 设为 `false` 时忽略该扩展 |
| `sections` | 否 | 页面内容区块，最多 30 个 |

每个 `sections` 项支持：

- `title`：区块标题
- `content`：说明段落
- `bullets`：要点字符串数组
- `links`：按钮数组，每项包含 `title` 与 `url`，链接仅允许 `http` / `https`

扩展文件不会执行外部代码；格式错误、ID 重复或链接不合法的文件会被跳过，并在侧边栏显示未加载提示。
