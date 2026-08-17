import { api } from './api';
import type { TodoItem } from '../types/TodoItem';

export const todoItemsService = {
  async list(): Promise<TodoItem[]> {
    const { data } = await api.get<TodoItem[]>('/api/todo-items');
    return data;
  },

  async create(title: string): Promise<TodoItem> {
    const { data } = await api.post<TodoItem>('/api/todo-items', { title });
    return data;
  },

  async complete(id: string): Promise<void> {
    await api.patch(`/api/todo-items/${id}/complete`);
  },
};
