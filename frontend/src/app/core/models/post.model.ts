export interface PostSummary {
  slug: string;
  title: string;
  excerpt: string;
  tag: string;
  date: string;
  readMinutes: number;
}

export interface Comment {
  id: number;
  author: string;
  body: string;
  createdAt: string;
  likeCount: number;
  isAuthor: boolean;
  parentCommentId: number | null;
}

export interface PostDetail {
  slug: string;
  title: string;
  content: string;
  tag: string;
  date: string;
  readMinutes: number;
  likeCount: number;
  comments: Comment[];
}

export interface CreateCommentRequest {
  author: string;
  body: string;
}
