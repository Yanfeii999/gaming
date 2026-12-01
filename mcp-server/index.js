#!/usr/bin/env node
import fs from "node:fs";
import path from "node:path";
import dotenv from "dotenv";
import { z } from "zod";
import { McpServer } from "@modelcontextprotocol/sdk/server/mcp.js";
import { StdioServerTransport } from "@modelcontextprotocol/sdk/server/stdio.js";

dotenv.config({ path: path.resolve(import.meta.dirname, ".env") });

const QUIZ_FOLDER = path.resolve(
  process.env.QUIZ_FOLDER_PATH || path.resolve(import.meta.dirname, "..", "publish", "DeTracNghiem")
);

const SUBFOLDERS = {
  Abcd: "ABCD",
  TrueFalse: "DungSai",
  ShortAnswer: "TraLoiNgan",
};

function safeResolveDocx(type, fileName) {
  if (!fileName || fileName.includes("..") || fileName.includes("/") || fileName.includes("\\") || path.isAbsolute(fileName)) {
    throw new Error("Tên file không hợp lệ (không được chứa đường dẫn hoặc '..').");
  }
  const folder = path.join(QUIZ_FOLDER, SUBFOLDERS[type]);
  const cleanName = fileName.toLowerCase().endsWith(".docx") ? fileName : `${fileName}.docx`;
  const fullPath = path.resolve(folder, cleanName);
  if (!fullPath.startsWith(path.resolve(folder))) {
    throw new Error("Truy cập file ngoài thư mục cho phép bị từ chối.");
  }
  return fullPath;
}

const server = new McpServer({
  name: "minigame-hub-mcp",
  version: "1.0.0",
});

server.tool(
  "get_app_info",
  "Lấy thông tin cấu hình và thư mục đề trắc nghiệm của Mini Game Hub.",
  {},
  async () => ({
    content: [
      {
        type: "text",
        text: JSON.stringify(
          {
            name: "Mini Game Hub MCP Server",
            version: "1.0.0",
            quizFolder: QUIZ_FOLDER,
            quizFolderExists: fs.existsSync(QUIZ_FOLDER),
          },
          null,
          2
        ),
      },
    ],
  })
);

server.tool(
  "list_games",
  "Liệt kê 4 chế độ trò chơi hiện có trong Mini Game Hub.",
  {},
  async () => ({
    content: [
      {
        type: "text",
        text: JSON.stringify(
          [
            { id: "Quiz", name: "Trắc nghiệm (Quiz)" },
            { id: "RandomPicker", name: "Quay random (RandomPicker)" },
            { id: "DuckRace", name: "Đua vịt 3D (DuckRace)" },
            { id: "Lottery", name: "Xổ số / Bốc thăm chữ (Lottery)" },
          ],
          null,
          2
        ),
      },
    ],
  })
);

server.tool(
  "list_quiz_files",
  "Liệt kê các file đề .docx trong DeTracNghiem (ABCD, DungSai, TraLoiNgan).",
  {
    type: z.enum(["Abcd", "TrueFalse", "ShortAnswer"]).optional().describe("Lọc theo loại đề (tùy chọn)"),
  },
  async ({ type }) => {
    const types = type ? [type] : Object.keys(SUBFOLDERS);
    const result = {};
    for (const t of types) {
      const dir = path.join(QUIZ_FOLDER, SUBFOLDERS[t]);
      result[t] = fs.existsSync(dir)
        ? fs.readdirSync(dir).filter((f) => f.toLowerCase().endsWith(".docx") && !f.startsWith("~$"))
        : [];
    }
    return {
      content: [{ type: "text", text: JSON.stringify(result, null, 2) }],
    };
  }
);

server.tool(
  "get_file_info",
  "Lấy thông tin kích thước và thời gian sửa đổi của một file đề .docx.",
  {
    type: z.enum(["Abcd", "TrueFalse", "ShortAnswer"]).describe("Loại đề trắc nghiệm"),
    fileName: z.string().min(1).describe("Tên file .docx (vd: Mau_TracNghiem_ABCD.docx)"),
  },
  async ({ type, fileName }) => {
    const fullPath = safeResolveDocx(type, fileName);
    if (!fs.existsSync(fullPath)) {
      return {
        isError: true,
        content: [{ type: "text", text: `Không tìm thấy file: ${fileName}` }],
      };
    }
    const stat = fs.statSync(fullPath);
    return {
      content: [
        {
          type: "text",
          text: JSON.stringify(
            {
              name: path.basename(fullPath),
              fullPath,
              sizeBytes: stat.size,
              lastModifiedUtc: stat.mtime.toISOString(),
            },
            null,
            2
          ),
        },
      ],
    };
  }
);

const transport = new StdioServerTransport();
await server.connect(transport);
